namespace RealtimeDictionary;

/// <summary>
/// What the extension sends when the reader clicks «مثال و توضیح بیشتر»: the saved
/// Lookup the Example is for.
/// </summary>
public sealed record MoreRequest(Guid? LookupId);
