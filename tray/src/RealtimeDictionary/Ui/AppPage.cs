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

    /// <summary>
    /// The web views' one setup, made for the first window that opens. Every web view of the
    /// app shares its folder, and Microsoft's web view refuses a second setup that differs.
    /// </summary>
    private static Task<CoreWebView2Environment>? _environment;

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
            var environment = await EnvironmentAsync(dataFolder, server.Settings.Choices.Now);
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
            ShowCannotOpen(window, view, AppText.In(server.Settings.Choices.Now));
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

    /// <summary>
    /// The web views' shared setup, in the language of the pages: in Persian, the text box's
    /// right-click menu then offers «جای گذاری» (paste). A language chosen later shows there
    /// from the next start. A setup that failed is made again by the next window: the web
    /// view may have been installed since. One that worked is never made again.
    /// </summary>
    private static async Task<CoreWebView2Environment> EnvironmentAsync(string dataFolder, AppChoicesNow choices)
    {
        _environment ??= CoreWebView2Environment.CreateAsync(
            null, Path.Combine(dataFolder, "WebView2"),
            new CoreWebView2EnvironmentOptions { Language = choices.InEnglish ? "en" : "fa" });
        try
        {
            return await _environment;
        }
        catch (Exception)
        {
            _environment = null;
            throw;
        }
    }

    /// <summary>Without Microsoft's web view (part of Windows 11) the page can't show; the window says so.</summary>
    private static void ShowCannotOpen(Form window, WebView2 view, AppText text)
    {
        view.Visible = false;
        window.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            RightToLeft = text.RightToLeft ? RightToLeft.Yes : RightToLeft.No,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11),
            Text = text.NoWebView,
        });
    }
}
