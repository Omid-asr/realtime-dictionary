namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader clicks one of the two links under a saved
/// Lookup, "Example and more" or "Not this meaning?": which Lookup it is, and the host of
/// the page the panel is on.
/// </summary>
public sealed record SavedLookupRequest(Guid? LookupId, string? Site);
