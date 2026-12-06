namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader changes a setting on the page: pressing Ctrl
/// twice turns Dictionary Mode on or off. A page can change nothing else.
/// </summary>
public sealed record PageSettingsChange(bool? DictionaryMode);
