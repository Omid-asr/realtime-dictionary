using static RealtimeDictionary.ReadingSide.UiAutomation;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Asks Windows' UI Automation for the name of the document a window shows: the first
/// Document element in it, which in the Kindle app is named by the book's title (its window
/// title is only "Kindle").
/// </summary>
internal static class DocumentNames
{
    /// <summary>The name of the first Document element in a window; null when there is none, or the window is gone.</summary>
    public static string? Of(nint window)
    {
        try
        {
            var automation = Automation;
            var document = automation.ElementFromHandle(window)
                ?.FindFirst(Descendants, automation.CreatePropertyCondition(ControlTypeProperty, DocumentControlType));
            return document?.GetCurrentPropertyValue(NameProperty) is string { Length: > 0 } name ? name : null;
        }
        catch (Exception)
        {
            // The window went away, or its program doesn't answer UI Automation, or not in time, or
            // runs as administrator: each comes as an exception of its own kind, and each means no name.
            return null;
        }
    }
}
