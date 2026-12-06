using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>What the reader's three choices say, at one moment.</summary>
/// <param name="ExplanationLanguage">"Persian" or "English": the Explanations', and the app's own words.</param>
/// <param name="Model">The id of the model that answers, one of <see cref="MeaningEngineSetup.Models"/>.</param>
/// <param name="TextSize">The panel's text: "small", "medium" or "large".</param>
public sealed record AppChoicesNow(string ExplanationLanguage, string Model, string TextSize)
{
    /// <summary>The model's setup, as the Meaning Engine asks it.</summary>
    public ModelSetup ModelSetup => MeaningEngineSetup.ModelOf(Model);

    /// <summary>Whether the app speaks English: the windows, the tray menu, the panel.</summary>
    public bool InEnglish => ExplanationLanguage == MeaningEngineSetup.English;
}

/// <summary>
/// The reader's choices of how the app answers, kept in the Notebook: the Explanation
/// Language, which is also the language of the windows, the tray menu and the panel; the
/// model that answers; and the size of the panel's text. The extension keeps a copy of the
/// language and the text size with the switches (<see cref="LookupSwitches"/>).
/// </summary>
/// <remarks>
/// Read from the Notebook once and then kept here, as the switches are. A value the Notebook
/// has that is not a choice now (a model no longer offered) counts as the default.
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
    private readonly Lock _oneAtATime = new();
    private volatile AppChoicesNow _now;

    public AppChoices(Notebook notebook)
    {
        _notebook = notebook;
        _now = new(
            OneOf(ExplanationLanguages, notebook.Setting(LanguageSetting), MeaningEngineSetup.DefaultExplanationLanguage),
            MeaningEngineSetup.ModelOf(notebook.Setting(ModelSetting)).Id,
            OneOf(TextSizes, notebook.Setting(TextSizeSetting), DefaultTextSize));
    }

    /// <summary>All three choices, as they were at one moment.</summary>
    public AppChoicesNow Now => _now;

    /// <summary>Raised after a choice changed, on the thread that changed it.</summary>
    public event Action? Changed;

    /// <summary>Whether each value given is one of its choices; one left null is.</summary>
    public static bool AreChoices(string? explanationLanguage, string? model, string? textSize) =>
        (explanationLanguage is null || ExplanationLanguages.Contains(explanationLanguage))
        && (model is null || MeaningEngineSetup.Models.Any(offered => offered.Id == model))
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

    private static string OneOf(IReadOnlyList<string> choices, string? saved, string otherwise) =>
        saved is not null && choices.Contains(saved) ? saved : otherwise;

    /// <summary>Saves a choice that changed; one that didn't is left as it is in the Notebook.</summary>
    private void Save(string name, string before, string after)
    {
        if (after != before) _notebook.SaveSetting(name, after);
    }
}
