using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// The reader's settings for reading, each kept in the Notebook: the switches of how a Lookup
/// starts (Pause, double-click, Dictionary Mode), the choices of how the app answers (the
/// Explanation Language, the model, the text size), the sites turned off, where the panel was
/// left, and the Windows reading apps the dictionary works in. The tray menu and the app's
/// windows show and change them; the extension's pages follow a copy (<see cref="PageSettings"/>),
/// and change a few of them (<see cref="PageSettingsChange"/>). Starting with Windows is a
/// setting of the app, not of reading, and is not here.
/// </summary>
public sealed record ReaderSettings(
    LookupSwitches Switches, AppChoices Choices, SitesOff SitesOff, PanelPlace PanelPlace, ReadingSide.ReadingAppList ReadingApps)
{
    /// <param name="others">The models the reader added, which the choice of model may name.</param>
    public static ReaderSettings Read(Notebook notebook, OtherModels others) =>
        new(new LookupSwitches(notebook), new AppChoices(notebook, others), new SitesOff(notebook), new PanelPlace(notebook),
            new ReadingSide.ReadingAppList(notebook));

    /// <summary>Raised after any of them changed, on the thread that changed it.</summary>
    public event Action? Changed
    {
        add
        {
            Switches.Changed += value;
            Choices.Changed += value;
            SitesOff.Changed += value;
            PanelPlace.Changed += value;
            ReadingApps.Changed += value;
        }
        remove
        {
            Switches.Changed -= value;
            Choices.Changed -= value;
            SitesOff.Changed -= value;
            PanelPlace.Changed -= value;
            ReadingApps.Changed -= value;
        }
    }

    /// <summary>The pages' copy, as the settings are now.</summary>
    public PageSettings ForPages
    {
        get
        {
            var (now, chosen) = (Switches.Now, Choices.Now);
            return new(now.Paused, now.DoubleClick, now.DictionaryMode, chosen.ExplanationLanguage, chosen.TextSize,
                SitesOff.Now, PanelPlace.Now);
        }
    }

    /// <summary>
    /// Why nothing is asked for a page at this address (or of this host), by the notice that
    /// says so; null when it may be. A page whose copy of the settings is old still asks.
    /// </summary>
    public string? WhyNothingStarts(string? address) =>
        Switches.Paused ? ExplainEvent.Paused : SitesOff.Covers(address) ? ExplainEvent.SiteOff : null;
}
