using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>What the three switches of how a Lookup starts say, at one moment.</summary>
public sealed record LookupSwitchesNow(bool Paused, bool DoubleClick, bool DictionaryMode);

/// <summary>
/// The three switches of how a Lookup starts, kept in the Notebook: double-click on a word
/// and Dictionary Mode, two extra ways in that stay off until the reader turns them on, and
/// Pause, which stops every Lookup, Ctrl+click's too, until it is turned off. Ctrl+click
/// itself has no switch. The extension keeps a copy, which it asks for again whenever its
/// tab gains focus.
/// </summary>
/// <remarks>
/// The switches are read from the Notebook once, and then kept here: every Explain and every
/// opening of the tray menu asks for them, and only <see cref="Set"/> changes them.
/// </remarks>
public sealed class LookupSwitches
{
    private const string PausedSetting = "paused";
    private const string DoubleClickSetting = "double-click";
    private const string DictionaryModeSetting = "dictionary-mode";

    private readonly Notebook _notebook;

    /// <summary>Changes one at a time, so that two at once can't both see the old value and both say they changed it.</summary>
    private readonly Lock _oneAtATime = new();

    private volatile LookupSwitchesNow _now;

    public LookupSwitches(Notebook notebook)
    {
        _notebook = notebook;
        _now = new(IsOn(PausedSetting), IsOn(DoubleClickSetting), IsOn(DictionaryModeSetting));
    }

    /// <summary>Whether the reader has paused the app: nothing starts a Lookup.</summary>
    public bool Paused => _now.Paused;

    /// <summary>Whether a double-click on a word starts a Lookup.</summary>
    public bool DoubleClick => _now.DoubleClick;

    /// <summary>Whether the pointer resting on a word starts a Lookup.</summary>
    public bool DictionaryMode => _now.DictionaryMode;

    /// <summary>All three switches, as they were at one moment.</summary>
    public LookupSwitchesNow Now => _now;

    /// <summary>Raised after a switch changed, on the thread that changed it.</summary>
    public event Action? Changed;

    /// <summary>Turns the switches given on or off; one left null stays as it is.</summary>
    public void Set(bool? paused = null, bool? doubleClick = null, bool? dictionaryMode = null) =>
        Change(before => new LookupSwitchesNow(
            paused ?? before.Paused, doubleClick ?? before.DoubleClick, dictionaryMode ?? before.DictionaryMode));

    /// <summary>
    /// Turns Dictionary Mode over, as the tray menu and Ctrl twice do, and says whether it is on
    /// now: two at once each turn it over, so neither is lost.
    /// </summary>
    public bool FlipDictionaryMode() => Change(before => before with { DictionaryMode = !before.DictionaryMode }).DictionaryMode;

    /// <summary>Changes the switches from what they are, saves what changed, and tells of it once the change is made; gives back what they are after.</summary>
    private LookupSwitchesNow Change(Func<LookupSwitchesNow, LookupSwitchesNow> change)
    {
        LookupSwitchesNow before, after;
        lock (_oneAtATime)
        {
            before = _now;
            after = change(before);
            if (after != before)
            {
                Save(PausedSetting, before.Paused, after.Paused);
                Save(DoubleClickSetting, before.DoubleClick, after.DoubleClick);
                Save(DictionaryModeSetting, before.DictionaryMode, after.DictionaryMode);
                _now = after;
            }
        }
        if (after != before) Changed?.Invoke();
        return after;
    }

    /// <summary>Whether a switch is on in the Notebook. Never set, it is off.</summary>
    private bool IsOn(string name) => _notebook.Setting(name) == "true";

    /// <summary>Saves a switch that changed; one that didn't is left as it is in the Notebook.</summary>
    private void Save(string name, bool before, bool after)
    {
        if (after != before) _notebook.SaveSetting(name, after ? "true" : "false");
    }
}
