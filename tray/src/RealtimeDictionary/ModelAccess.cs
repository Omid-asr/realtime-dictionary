using System.Globalization;
using Microsoft.Data.Sqlite;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>What keeps new Lookups from the model now, and the month's cost reminder, as the windows, the panel and the tray icon show them.</summary>
/// <param name="Stop">
/// The stop, by the notice the panel gets: <see cref="ExplainEvent.MonthLimit"/> or
/// <see cref="ExplainEvent.SpendLimit"/>; null when there is none.
/// </param>
/// <param name="Offline">Whether the last try to reach a model's company, or Anthropic's servers in "try again", failed.</param>
/// <param name="CostReminder">Whether the month's cost passed the reminder ($10) and hasn't reached the stop.</param>
public sealed record ModelAccessNow(string? Stop, bool Offline, bool CostReminder);

/// <summary>A Windows notification the app makes: each at most once a month.</summary>
public enum Announcement
{
    /// <summary>The month's cost passed the reminder ($10).</summary>
    CostReminder,

    /// <summary>The month's cost reached the stop ($20).</summary>
    MonthLimit,

    /// <summary>Anthropic refused a call: the account's spend limit is reached.</summary>
    SpendLimit,
}

/// <summary>
/// Keeps the reader inside the budget, and knows when the models can't be reached. The month is a
/// calendar month in UTC; its cost is every call it ended, whatever company's model made it.
/// From $10 the reader is reminded; at $20 no model is asked anything until the next month.
/// When Anthropic refuses a call because its own spend limit is reached, the app shows the
/// same stop for the rest of the month while one of Claude's models is chosen, but asks again
/// at each Lookup: a refused call costs nothing, and the stop lifts as soon as the limit is
/// raised. Only Anthropic's own answer lifts it: another company's says nothing of Anthropic's
/// limit. A call that couldn't reach its company at all means this PC is most likely not on
/// the internet, until a call or the "try again" check gets through. Answers from the Notebook
/// never ask a model, so none of this stops them.
/// </summary>
/// <remarks>
/// The reminder and the stop are each announced once a month (a Windows notification), also
/// across restarts of the app: the month each was last announced in is a setting of this PC.
/// Whether the models could be reached is known only from the last try: after a restart, the
/// app counts on the internet until a call fails.
/// </remarks>
public sealed class ModelAccess : IAsyncDisposable
{
    /// <summary>The month's cost, in US dollars, from which the reader is reminded.</summary>
    /// <remarks>The windows (<c>REMINDER_AT</c> in <c>Pages/windows.js</c>) write it too; a test checks that they agree.</remarks>
    public const int ReminderAtUsd = 10;

    /// <summary>The month's cost, in US dollars, at which no model is asked anything more.</summary>
    /// <remarks>
    /// The windows (<c>STOP_AT</c> in <c>Pages/windows.js</c>) and the panel's line for the stop
    /// (<c>content/panel.js</c>) write it too; a test checks that they agree.
    /// </remarks>
    public const int StopAtUsd = 20;

    /// <summary>Costs are counted in billionths of a US dollar, as the ledger keeps them.</summary>
    private const long NanoUsdPerUsd = 1_000_000_000;

    /// <summary>The month ("yyyy-MM") in which Anthropic last refused a call for its spend limit.</summary>
    private const string SpendLimitSetting = "spend-limit-month";

    /// <summary>The months ("yyyy-MM") in which the reminder and the stop were last announced.</summary>
    private const string ReminderAnnouncedSetting = "cost-reminder-announced-month";
    private const string StopAnnouncedSetting = "stop-announced-month";

    /// <summary>Where "try again" looks for Anthropic's servers. Any answer from them will do: nothing is asked or sent.</summary>
    private static readonly Uri AnthropicAddress = new("https://api.anthropic.com/");

    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How often the app looks whether a new month has begun, which lifts the stop and the reminder.</summary>
    private static readonly TimeSpan LookAgainEvery = TimeSpan.FromMinutes(1);

    private readonly Notebook _notebook;
    private readonly HttpClient _anthropic;
    private readonly AppChoices _choices;
    private readonly TimeProvider _clock;
    private readonly ITimer _newMonthWatch;
    private readonly Lock _lock = new();
    private bool _offline;

    /// <summary>What the listeners of <see cref="Changed"/> were last told.</summary>
    private ModelAccessNow _told;

    /// <param name="anthropic">How Anthropic's servers are reached: the same way the calls to Claude are.</param>
    /// <param name="choices">The reader's choices: whether the model chosen is Claude's says whether Anthropic's limit matters.</param>
    public ModelAccess(Notebook notebook, HttpClient anthropic, AppChoices choices, TimeProvider clock)
    {
        _notebook = notebook;
        _anthropic = anthropic;
        _choices = choices;
        _clock = clock;
        _told = Read();
        _newMonthWatch = clock.CreateTimer(_ => LookAgainQuietly(), null, LookAgainEvery, LookAgainEvery);
        choices.Changed += LookAgain;
    }

    /// <summary>
    /// Raised, on whatever thread, when what keeps Lookups from the model changed, or the reminder
    /// came or went: after a call, after "try again", and when a new month begins.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Raised, on whatever thread, when the reminder or a stop is due its Windows notification.
    /// Each is raised once a month.
    /// </summary>
    public event Action<Announcement>? Announced;

    /// <summary>What keeps Lookups from the model at this moment, read again from the ledger each time it is asked.</summary>
    public ModelAccessNow Now
    {
        get { lock (_lock) return Read(); }
    }

    /// <summary>
    /// Why no call may be made to any company's model now, by the notice the panel gets; null
    /// when one may. Asked before every call, a model's trial included.
    /// </summary>
    public string? WhyNoCall() => MonthCost() >= StopAtUsd * NanoUsdPerUsd ? ExplainEvent.MonthLimit : null;

    /// <summary>
    /// After a call to a model, once its cost is written down: what came of it says whether
    /// the company could be reached, and, for Anthropic, whether its spend limit is reached.
    /// Announces the reminder or the stop when either is due.
    /// </summary>
    /// <param name="company">The company whose model was called, as <see cref="ModelCall.Company"/> names it.</param>
    /// <param name="problem">The notice the call ended with; null when it was answered.</param>
    public void CallEnded(string company, string? problem)
    {
        Announcement? due;
        lock (_lock)
        {
            _offline = problem == ExplainEvent.Offline;
            if (problem == ExplainEvent.SpendLimit) _notebook.SaveSetting(SpendLimitSetting, ThisMonth());
            // Anthropic answered: its limit is not reached, or no longer.
            else if (problem is null && AnsweringModel.IsAnthropic(company) && SpendLimitReached())
                _notebook.ForgetSetting(SpendLimitSetting);
            due = TakeDueAnnouncement();
        }
        if (due is { } announcement) Announced?.Invoke(announcement);
        LookAgain();
    }

    /// <summary>
    /// "Try again": looks whether Anthropic's servers can be reached now, which ends no
    /// internet or begins it. Nothing is asked of Claude, and nothing is paid.
    /// </summary>
    public async Task CheckConnectionAsync(CancellationToken cancel)
    {
        bool reached;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(CheckTimeout);
        try
        {
            using var look = new HttpRequestMessage(HttpMethod.Head, AnthropicAddress);
            using var _ = await _anthropic.SendAsync(look, timeout.Token);
            reached = true;
        }
        catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            reached = false;
        }
        lock (_lock) _offline = !reached;
        LookAgain();
    }

    /// <summary>The notification due now, if any; once taken, it is written down as announced for this month.</summary>
    private Announcement? TakeDueAnnouncement()
    {
        var month = ThisMonth();
        var cost = MonthCost();
        if (StopAt(cost) is { } stop)
        {
            if (_notebook.Setting(StopAnnouncedSetting) == month) return null;
            _notebook.SaveSetting(StopAnnouncedSetting, month);
            if (stop == ExplainEvent.SpendLimit) return Announcement.SpendLimit;
            // The stop at $20 says more than the reminder: that one is not announced after it.
            _notebook.SaveSetting(ReminderAnnouncedSetting, month);
            return Announcement.MonthLimit;
        }
        if (cost < ReminderAtUsd * NanoUsdPerUsd || _notebook.Setting(ReminderAnnouncedSetting) == month) return null;
        _notebook.SaveSetting(ReminderAnnouncedSetting, month);
        return Announcement.CostReminder;
    }

    /// <summary>Tells the listeners of <see cref="Changed"/> when what they show is no longer what they were told.</summary>
    private void LookAgain()
    {
        bool changed;
        lock (_lock)
        {
            var now = Read();
            changed = now != _told;
            _told = now;
        }
        if (changed) Changed?.Invoke();
    }

    /// <summary>Looks again from the timer, where nobody would hear of a problem: the next look will do.</summary>
    private void LookAgainQuietly()
    {
        try
        {
            LookAgain();
        }
        catch (Exception e) when (e is SqliteException or ObjectDisposedException)
        {
            // The Notebook's file is busy, or the app is closing.
        }
    }

    private ModelAccessNow Read()
    {
        var cost = MonthCost();
        return new(StopAt(cost), _offline,
            CostReminder: cost >= ReminderAtUsd * NanoUsdPerUsd && cost < StopAtUsd * NanoUsdPerUsd);
    }

    /// <summary>
    /// The stop at this month's cost, by its notice: the app's own first, then Anthropic's,
    /// which stops only Claude's models; null when there is none.
    /// </summary>
    private string? StopAt(long cost) =>
        cost >= StopAtUsd * NanoUsdPerUsd ? ExplainEvent.MonthLimit
        : SpendLimitReached() && _choices.Model.IsClaudes ? ExplainEvent.SpendLimit
        : null;

    private bool SpendLimitReached() => _notebook.Setting(SpendLimitSetting) == ThisMonth();

    private long MonthCost()
    {
        var today = _clock.GetUtcNow().UtcDateTime;
        return _notebook.CostOfMonth(new DateOnly(today.Year, today.Month, 1));
    }

    private string ThisMonth() => _clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    /// <summary>Stops looking for a new month, once a look under way has ended, and for a change of model.</summary>
    public ValueTask DisposeAsync()
    {
        _choices.Changed -= LookAgain;
        return _newMonthWatch.DisposeAsync();
    }
}
