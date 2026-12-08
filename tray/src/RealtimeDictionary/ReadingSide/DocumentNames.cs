using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Asks Windows' UI Automation for the name of the document a window shows: the first
/// Document element in it, which in the Kindle app is named by the book's title (its window
/// title is only "Kindle"). Only the few calls this needs are declared here.
/// </summary>
internal static class DocumentNames
{
    private const int ControlTypeProperty = 30003, NameProperty = 30005, DocumentControlType = 50030;
    private const int Descendants = 4;

    /// <summary>
    /// One UI Automation for the app, made on first use, and tried again on the next when it
    /// couldn't be made. Any of the worker threads may use it.
    /// </summary>
    private static IUIAutomation Automation => _automation ??=
        (IUIAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e"))!)!;

    private static IUIAutomation? _automation;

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

    // The interfaces as UIAutomationClient.h declares them, up to the last method used here; the
    // methods before it that aren't used only keep their places.

    [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomation
    {
        void CompareElements();
        void CompareRuntimeIds();
        void GetRootElement();
        IUIAutomationElement? ElementFromHandle(nint window);
        void ElementFromPoint();
        void GetFocusedElement();
        void GetRootElementBuildCache();
        void ElementFromHandleBuildCache();
        void ElementFromPointBuildCache();
        void GetFocusedElementBuildCache();
        void CreateTreeWalker();
        void GetControlViewWalker();
        void GetContentViewWalker();
        void GetRawViewWalker();
        void GetRawViewCondition();
        void GetControlViewCondition();
        void GetContentViewCondition();
        void CreateCacheRequest();
        void CreateTrueCondition();
        void CreateFalseCondition();
        IUIAutomationCondition CreatePropertyCondition(int property, [MarshalAs(UnmanagedType.Struct)] object value);
    }

    [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationElement
    {
        void SetFocus();
        void GetRuntimeId();
        IUIAutomationElement? FindFirst(int scope, IUIAutomationCondition condition);
        void FindAll();
        void FindFirstBuildCache();
        void FindAllBuildCache();
        void BuildUpdatedCache();
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCurrentPropertyValue(int property);
    }

    [ComImport, Guid("352ffba8-0973-437c-a61f-f64cafd81df9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IUIAutomationCondition
    {
    }
}
