using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Windows' UI Automation, through which the reading side asks a program what it shows: the
/// Kindle app's book (<see cref="DocumentNames"/>) and Word's text (<see cref="DocumentTexts"/>).
/// Only the few calls these need are declared here, as UIAutomationClient.h declares them, up to
/// the last method used; the methods before it that aren't used only keep their places.
/// </summary>
internal static class UiAutomation
{
    public const int ControlTypeProperty = 30003, NameProperty = 30005, DocumentControlType = 50030;
    public const int TextPatternId = 10014;

    /// <summary>TreeScope_Descendants.</summary>
    public const int Descendants = 4;

    /// <summary>
    /// One UI Automation for the app, made on first use, and tried again on the next when it
    /// couldn't be made. It is asked on the worker threads only, never on a thread with windows;
    /// two of them may ask at once (Word's text at a rest and at a click).
    /// </summary>
    public static IUIAutomation Automation
    {
        get
        {
            lock (Making)
                return _automation ??= (IUIAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e"))!)!;
        }
    }

    private static IUIAutomation? _automation;
    private static readonly Lock Making = new();

    /// <summary>A point on the screen, as UI Automation takes it: in the screen's own pixels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct PointOnScreen(int X, int Y);

    /// <summary>TextUnit: what a text range is moved or grown by.</summary>
    public enum TextUnit { Character = 0, Format = 1, Word = 2, Line = 3, Paragraph = 4, Page = 5, Document = 6 }

    /// <summary>TextPatternRangeEndpoint.</summary>
    public enum RangeEndpoint { Start = 0, End = 1 }

    [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomation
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
    public interface IUIAutomationElement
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
        void GetCurrentPropertyValueEx();
        void GetCachedPropertyValue();
        void GetCachedPropertyValueEx();
        void GetCurrentPatternAs();
        void GetCachedPatternAs();
        [return: MarshalAs(UnmanagedType.IUnknown)]
        object? GetCurrentPattern(int pattern);
    }

    [ComImport, Guid("352ffba8-0973-437c-a61f-f64cafd81df9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationCondition
    {
    }

    [ComImport, Guid("32eba289-3583-42c9-9c59-3b6d9a1e9b6a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationTextPattern
    {
        IUIAutomationTextRange RangeFromPoint(PointOnScreen point);
        void RangeFromChild();
        IUIAutomationTextRangeArray GetSelection();
    }

    [ComImport, Guid("ce4ae76a-e717-4c98-81ea-47371d028eb6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationTextRangeArray
    {
        int Length { get; }
        IUIAutomationTextRange GetElement(int index);
    }

    [ComImport, Guid("a543cc6a-f4ae-494b-8239-c814481187a8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationTextRange
    {
        IUIAutomationTextRange Clone();
        void Compare();
        int CompareEndpoints(RangeEndpoint endpoint, IUIAutomationTextRange other, RangeEndpoint otherEndpoint);
        void ExpandToEnclosingUnit(TextUnit unit);
        void FindAttribute();
        void FindText();
        void GetAttributeValue();
        [return: MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_R8)]
        double[]? GetBoundingRectangles();
        void GetEnclosingElement();
        [return: MarshalAs(UnmanagedType.BStr)]
        string? GetText(int maxLength);
        int Move(TextUnit unit, int count);
        int MoveEndpointByUnit(RangeEndpoint endpoint, TextUnit unit, int count);
        void MoveEndpointByRange(RangeEndpoint endpoint, IUIAutomationTextRange other, RangeEndpoint otherEndpoint);
    }
}
