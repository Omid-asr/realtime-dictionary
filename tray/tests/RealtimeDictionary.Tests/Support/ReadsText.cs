using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests.Support;

/// <summary>A test of the reading side, which needs English among Windows' text recognition languages; skipped without.</summary>
public sealed class ReadsTextFactAttribute : FactAttribute
{
    public ReadsTextFactAttribute() => Skip = ReadsText.SkipReason;
}

/// <inheritdoc cref="ReadsTextFactAttribute"/>
public sealed class ReadsTextTheoryAttribute : TheoryAttribute
{
    public ReadsTextTheoryAttribute() => Skip = ReadsText.SkipReason;
}

internal static class ReadsText
{
    /// <summary>Why a test of the reading side can't run here: no English among Windows' text recognition languages.</summary>
    public static string? SkipReason =>
        TextRecognition.InEnglish() is null ? "Windows here has no English text recognition, which the reading side needs." : null;
}
