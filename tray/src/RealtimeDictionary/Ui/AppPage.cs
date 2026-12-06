using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// How both of the app's windows show its pages: a web view (WebView2) that adds this
/// start's secret to every request the page makes to the app, goes nowhere but the app's
/// own pages, and offers a right-click menu only where text is typed.
/// </summary>
internal static class AppPage
{
    /// <summary>The web view's own names for the items of a text box's right-click menu that are kept.</summary>
    private static readonly HashSet<string> TextMenuItems = ["undo", "redo", "cut", "copy", "paste", "selectAll"];

    /// <summary>The address of the app's pages, ending in "/app/".</summary>
    public static string Address(TrayServer server) => $"http://127.0.0.1:{server.Port}/app/";

    /// <summary>
    /// Starts the window's web view, set up for the app's pages. Null when the window was
    /// closed meanwhile, or when Microsoft's web view isn't on this PC: then the window says so.
    /// </summary>
    public static async Task<CoreWebView2?> StartAsync(Form window, WebView2 view, TrayServer server, string dataFolder)
    {
        try
        {
            // In Persian, like the pages: the text box's right-click menu then offers «جای گذاری» (paste).
            var environment = await CoreWebView2Environment.CreateAsync(
                null, Path.Combine(dataFolder, "WebView2"), new CoreWebView2EnvironmentOptions { Language = "fa" });
            if (window.IsDisposed) return null;
            await view.EnsureCoreWebView2Async(environment);
        }
        catch (Exception) when (window.IsDisposed)
        {
            // Closed while the web view was still starting.
            return null;
        }
        catch (Exception e) when (e is WebView2RuntimeNotFoundException or COMException or InvalidOperationException)
        {
            ShowCannotOpen(window, view);
            return null;
        }
        if (window.IsDisposed) return null;

        var web = view.CoreWebView2;
        // Every request the page makes to the app carries the secret; nothing else gets it.
        web.AddWebResourceRequestedFilter($"{Address(server)}*", CoreWebView2WebResourceContext.All);
        web.WebResourceRequested += (_, e) => e.Request.Headers.SetHeader(TrayServer.WindowSecretHeader, server.WindowSecret);
        // Only the app's own pages: no other address opens here or in a new window.
        web.NavigationStarting += (_, e) =>
        {
            if (!e.Uri.StartsWith(Address(server), StringComparison.Ordinal)) e.Cancel = true;
        };
        web.NewWindowRequested += (_, e) => e.Handled = true;
        // A right-click works only where text is typed, and offers only cut, copy and paste
        // (pasting the key is the first thing a reader does in the main window); elsewhere it does nothing.
        web.ContextMenuRequested += (_, e) =>
        {
            if (!e.ContextMenuTarget.IsEditable)
            {
                e.Handled = true;
                return;
            }
            var items = e.MenuItems;
            for (var i = items.Count - 1; i >= 0; i--)
                if (!TextMenuItems.Contains(items[i].Name)) items.RemoveAt(i);
        };
        web.Settings.AreDevToolsEnabled = false;
        web.Settings.IsStatusBarEnabled = false;
        web.Settings.AreBrowserAcceleratorKeysEnabled = false;
        web.Settings.IsGeneralAutofillEnabled = false;
        web.Settings.IsPasswordAutosaveEnabled = false;
        return web;
    }

    /// <summary>Without Microsoft's web view (part of Windows 11) the page can't show; the window says so.</summary>
    private static void ShowCannotOpen(Form window, WebView2 view)
    {
        view.Visible = false;
        window.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            RightToLeft = RightToLeft.Yes,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11),
            Text = "این پنجره باز نشد، چون بخشِ نمایشِ صفحه‌ی ویندوز (WebView2) روی این کامپیوتر نیست. " +
                   "دیکشنری همچنان کار می‌کند.",
        });
    }
}
