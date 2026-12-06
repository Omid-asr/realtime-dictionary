using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>What the reader's three choices say, at one moment.</summary>
/// <param name="ExplanationLanguage">"Persian" or "English": the Explanations', and the app's own words.</param>
/// <param name="Model">
/// The model that answers, by its <see cref="AnsweringModel.ChoiceId"/>: the id of one of Claude's
/// models, or the choice of a model the reader added.
/// </param>
/// <param name="TextSize">The panel's text: "small", "medium" or "large".</param>
public sealed record AppChoicesNow(string ExplanationLanguage, string Model, string TextSize)
{
    /// <summary>Whether the app speaks English: the windows, the tray menu, the panel.</summary>
    public bool InEnglish => ExplanationLanguage == MeaningEngineSetup.English;
}

/// <summary>
/// The reader's choices of how the app answers, kept in the Notebook: the Explanation
/// Language, which is also the language of the windows, the tray menu and the panel; the
/// model that answers, one of Claude's or one the reader added; and the size of the panel's
/// text. The extension keeps a copy of the language and the text size with the switches
/// (<see cref="LookupSwitches"/>).
/// </summary>
/// <remarks>
/// Read from the Notebook once and then kept here, as the switches are. A value the Notebook
/// has that is not a choice now (a model no longer offered, or removed) counts as the default;
/// when the reader removes the model in use, the choice goes back to the default.
/// </remarks>
public sealed class AppChoices
{
    private const string LanguageSetting = "explanation-language";
    private const string ModelSetting = "model";
    private const string TextSizeSetting = "text-size";

    public static readonly IReadOnlyList<string> ExplanationLanguages = [MeaningEngineSetup.Persian, MeaningEngineSetup.English];
    public static readonly IReadOnlyList<string> TextSizes = ["small", "medium", "large"];
    public const string DefaultTextSize = "medium";

    private readonly Notebook _notebook;
    private readonly OtherModels _others;
    private readonly Lock _oneAtATime = new();
    private volatile AppChoicesNow _now;

    public AppChoices(Notebook notebook, OtherModels others)
    {
        _notebook = notebook;
        _others = others;
        var model = notebook.Setting(ModelSetting);
        _now = new(
            OneOf(ExplanationLanguages, notebook.Setting(LanguageSetting), MeaningEngineSetup.DefaultExplanationLanguage),
            IsModel(model) ? model! : MeaningEngineSetup.DefaultModel.Id,
            OneOf(TextSizes, notebook.Setting(TextSizeSetting), DefaultTextSize));
        others.Changed += BackToTheDefaultWhenRemoved;
    }

    /// <summary>All three choices, as they were at one moment.</summary>
    public AppChoicesNow Now => _now;

    /// <summary>The model chosen now, as the Meaning Engine asks it.</summary>
    public AnsweringModel Model => ModelOf(_now.Model);

    /// <summary>The models the reader can choose: Claude's three, then every one added, in the order they were.</summary>
    public IReadOnlyList<AnsweringModel> Models =>
        [.. MeaningEngineSetup.Models, .. _others.AnsweringModels];

    /// <summary>Raised after a choice changed, on the thread that changed it.</summary>
    public event Action? Changed;

    /// <summary>Whether each value given is one of its choices; one left null is.</summary>
    public bool AreChoices(string? explanationLanguage, string? model, string? textSize) =>
        (explanationLanguage is null || ExplanationLanguages.Contains(explanationLanguage))
        && (model is null || IsModel(model))
        && (textSize is null || TextSizes.Contains(textSize));

    /// <summary>
    /// Makes the choices given; one left null stays as it is. The caller has checked them with
    /// <see cref="AreChoices"/>: a value that isn't one of its choices is a mistake of the code.
    /// </summary>
    public void Set(string? explanationLanguage = null, string? model = null, string? textSize = null)
    {
        if (!AreChoices(explanationLanguage, model, textSize)) throw new ArgumentException("Not one of the choices.");
        bool changed;
        lock (_oneAtATime)
        {
            var before = _now;
            var after = new AppChoicesNow(
                explanationLanguage ?? before.ExplanationLanguage, model ?? before.Model, textSize ?? before.TextSize);
            changed = after != before;
            if (changed)
            {
                Save(LanguageSetting, before.ExplanationLanguage, after.ExplanationLanguage);
                Save(ModelSetting, before.Model, after.Model);
                Save(TextSizeSetting, before.TextSize, after.TextSize);
                _now = after;
            }
        }
        if (changed) Changed?.Invoke();
    }

    /// <summary>A model by its choice; one that is not offered (any more) is the default.</summary>
    private AnsweringModel ModelOf(string choiceId) =>
        MeaningEngineSetup.ClaudeModel(choiceId) ?? (AnsweringModel?)_others.ModelOf(choiceId) ?? MeaningEngineSetup.DefaultModel;

    /// <summary>Whether a model can be chosen: one of Claude's, or one the reader added (which has its price).</summary>
    private bool IsModel(string? choiceId) => MeaningEngineSetup.ClaudeModel(choiceId) is not null || _others.ModelOf(choiceId) is not null;

    /// <summary>The model in use was removed, or its company: from now on the default answers.</summary>
    private void BackToTheDefaultWhenRemoved()
    {
        if (!IsModel(_now.Model)) Set(model: MeaningEngineSetup.DefaultModel.Id);
    }

    private static string OneOf(IReadOnlyList<string> choices, string? saved, string otherwise) =>
        saved is not null && choices.Contains(saved) ? saved : otherwise;

    /// <summary>Saves a choice that changed; one that didn't is left as it is in the Notebook.</summary>
    private void Save(string name, string before, string after)
    {
        if (after != before) _notebook.SaveSetting(name, after);
    }
}
