namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader clicks one of the two links under a saved
/// Lookup, "Example and more" or "Not this meaning?": which Lookup it is.
/// </summary>
public sealed record SavedLookupRequest(Guid? LookupId);
