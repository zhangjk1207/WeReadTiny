using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WeReadTiny;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        string testDirectory = Path.Combine(Path.GetTempPath(), "WeReadTiny.Tests", Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(testDirectory);
            TestDefaults();
            TestNormalization();
            TestSettingsMigration();
            TestOverwrite(testDirectory);
            TestRoundTrip(testDirectory);
            TestCorruptFileRecovery(testDirectory);
            TestLegacyDataMigration(testDirectory);
            TestToolbarVisibilityPolicy();
            TestWebViewEnvironment();
            TestWebViewPageBridge();
            TestNavigationPolicy();
            TestWindowResizePolicy();
            TestWindowStyles();
            TestOpacityPolicy();
            TestMainFormLayout(testDirectory);
            TestToolbarAutoHideIgnoresToolbarFocus(testDirectory);
            Console.WriteLine("All tests passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            if (Directory.Exists(testDirectory))
            {
                Directory.Delete(testDirectory, true);
            }
        }
    }

    private static void TestDefaults()
    {
        AppSettings settings = AppSettings.CreateDefault();
        AssertEqual(400, settings.Width, "default width");
        AssertEqual(600, settings.Height, "default height");
        AssertEqual(1.0, settings.Opacity, "default opacity");
        AssertEqual(true, settings.AlwaysOnTop, "default top-most state");
        AssertEqual("light", settings.Theme, "default theme");
        AssertEqual(true, settings.AutoHideToolbar, "default toolbar auto-hide");
        AssertEqual(true, settings.GlobalHotkeysEnabled, "default global hotkeys");
        AssertEqual(AppSettings.CurrentVersion, settings.Version, "default settings version");
    }

    private static void TestNormalization()
    {
        AppSettings settings = new AppSettings
        {
            Width = 10,
            Height = 10,
            Opacity = 5.0,
            Theme = "unknown"
        };

        settings.Normalize();
        AssertEqual(AppSettings.MinimumWidth, settings.Width, "minimum width");
        AssertEqual(AppSettings.MinimumHeight, settings.Height, "minimum height");
        AssertEqual(1.0, settings.Opacity, "maximum opacity");
        AssertEqual("light", settings.Theme, "invalid theme fallback");

        settings.Opacity = 0.1;
        settings.Normalize();
        AssertEqual(0.3, settings.Opacity, "minimum opacity");
    }

    private static void TestSettingsMigration()
    {
        AppSettings legacy = new AppSettings
        {
            Width = 400,
            Height = 600,
            Opacity = 1.0,
            Theme = "dark"
        };

        legacy.Normalize();
        AssertEqual(true, legacy.AutoHideToolbar, "legacy toolbar auto-hide migration");
        AssertEqual(true, legacy.GlobalHotkeysEnabled, "legacy global hotkeys migration");
        AssertEqual(AppSettings.CurrentVersion, legacy.Version, "legacy settings version migration");

        legacy.AutoHideToolbar = false;
        legacy.GlobalHotkeysEnabled = false;
        legacy.Normalize();
        AssertEqual(false, legacy.AutoHideToolbar, "explicit disabled toolbar auto-hide");
        AssertEqual(false, legacy.GlobalHotkeysEnabled, "explicit disabled global hotkeys");

        AppSettings versionTwo = new AppSettings
        {
            Width = 400,
            Height = 600,
            Opacity = 1.0,
            Theme = "dark",
            AutoHideToolbar = false,
            Version = 2
        };
        versionTwo.Normalize();
        AssertEqual(false, versionTwo.AutoHideToolbar, "version 2 keeps explicit toolbar auto-hide");
        AssertEqual(true, versionTwo.GlobalHotkeysEnabled, "version 2 enables global hotkeys");
        AssertEqual(AppSettings.CurrentVersion, versionTwo.Version, "version 2 settings version migration");
    }

    private static void TestOverwrite(string testDirectory)
    {
        string path = Path.Combine(testDirectory, "overwrite.json");
        SettingsStore store = new SettingsStore(path);
        AppSettings first = AppSettings.CreateDefault();
        first.Theme = "dark";
        store.Save(first);

        AppSettings second = AppSettings.CreateDefault();
        second.Theme = "light";
        second.Opacity = 0.6;
        store.Save(second);

        AppSettings actual = store.Load();
        AssertEqual("light", actual.Theme, "overwritten theme");
        AssertEqual(0.6, actual.Opacity, "overwritten opacity");
        AssertEqual(false, File.Exists(path + ".tmp") && new FileInfo(path + ".tmp").Length > 0, "temporary file cleaned up");
    }

    private static void TestRoundTrip(string testDirectory)
    {
        string path = Path.Combine(testDirectory, "round-trip.json");
        SettingsStore store = new SettingsStore(path);
        AppSettings expected = new AppSettings
        {
            X = 120,
            Y = 240,
            Width = 720,
            Height = 880,
            Opacity = 0.72,
            AlwaysOnTop = false,
            Theme = "dark",
            AutoHideToolbar = false,
            GlobalHotkeysEnabled = false,
            Version = AppSettings.CurrentVersion
        };

        store.Save(expected);
        AppSettings actual = store.Load();

        AssertEqual(expected.X, actual.X, "saved x");
        AssertEqual(expected.Y, actual.Y, "saved y");
        AssertEqual(expected.Width, actual.Width, "saved width");
        AssertEqual(expected.Height, actual.Height, "saved height");
        AssertEqual(expected.Opacity, actual.Opacity, "saved opacity");
        AssertEqual(expected.AlwaysOnTop, actual.AlwaysOnTop, "saved top-most state");
        AssertEqual(expected.Theme, actual.Theme, "saved theme");
        AssertEqual(expected.AutoHideToolbar, actual.AutoHideToolbar, "saved toolbar auto-hide");
        AssertEqual(expected.GlobalHotkeysEnabled, actual.GlobalHotkeysEnabled, "saved global hotkeys");
        AssertEqual(expected.Version, actual.Version, "saved settings version");
    }

    private static void TestCorruptFileRecovery(string testDirectory)
    {
        string path = Path.Combine(testDirectory, "corrupt.json");
        File.WriteAllText(path, "{ this is not json");

        AppSettings settings = new SettingsStore(path).Load();

        AssertEqual(400, settings.Width, "corrupt file default width");
        AssertEqual(1.0, settings.Opacity, "corrupt file default opacity");
    }

    private static void TestLegacyDataMigration(string testDirectory)
    {
        string missingLegacy = Path.Combine(testDirectory, "legacy-missing");
        string missingCurrent = Path.Combine(testDirectory, "current-missing");
        AssertEqual(false, LegacyDataMigration.Migrate(missingLegacy, missingCurrent), "no legacy data to migrate");

        string legacyRoot = Path.Combine(testDirectory, "legacy");
        string currentRoot = Path.Combine(testDirectory, "current");
        Directory.CreateDirectory(Path.Combine(legacyRoot, "WebView2", "EBWebView"));
        File.WriteAllText(Path.Combine(legacyRoot, "settings.json"), "{}");
        File.WriteAllText(Path.Combine(legacyRoot, "WebView2", "EBWebView", "Cookies"), "cookie-data");

        AssertEqual(true, LegacyDataMigration.Migrate(legacyRoot, currentRoot), "legacy data migrated");
        AssertEqual(true, File.Exists(Path.Combine(currentRoot, "settings.json")), "settings migrated");
        AssertEqual(true, File.Exists(Path.Combine(currentRoot, "WebView2", "EBWebView", "Cookies")), "webview data migrated");
        AssertEqual(false, Directory.Exists(legacyRoot), "legacy directory cleaned up");
        AssertEqual(false, LegacyDataMigration.Migrate(legacyRoot, currentRoot), "migration idempotent");

        string secondLegacy = Path.Combine(testDirectory, "legacy-second");
        Directory.CreateDirectory(secondLegacy);
        File.WriteAllText(Path.Combine(secondLegacy, "settings.json"), "legacy");
        AssertEqual(false, LegacyDataMigration.Migrate(secondLegacy, currentRoot), "existing settings are not overwritten");
        AssertEqual("{}", File.ReadAllText(Path.Combine(currentRoot, "settings.json")), "existing settings kept");
    }

    private static void TestToolbarVisibilityPolicy()
    {
        AssertEqual(true, ToolbarVisibilityPolicy.ShouldShow(false, false, false, 100, TimeSpan.FromSeconds(10)), "disabled auto-hide");
        AssertEqual(true, ToolbarVisibilityPolicy.ShouldShow(true, true, false, 100, TimeSpan.FromMilliseconds(500)), "startup grace period");
        AssertEqual(false, ToolbarVisibilityPolicy.ShouldShow(true, true, false, 100, TimeSpan.FromSeconds(2)), "hide after delay");
        AssertEqual(true, ToolbarVisibilityPolicy.ShouldShow(true, false, true, 4, TimeSpan.FromSeconds(2)), "top-edge reveal");
        AssertEqual(true, ToolbarVisibilityPolicy.ShouldShow(true, true, true, 30, TimeSpan.FromSeconds(2)), "toolbar hover retention");
        AssertEqual(false, ToolbarVisibilityPolicy.ShouldShow(true, true, true, 80, TimeSpan.FromSeconds(2)), "hide below toolbar");
    }

    private static void TestWebViewEnvironment()
    {
        AssertEqual("--hide-scrollbars", WebViewEnvironment.CreateOptions().AdditionalBrowserArguments, "WebView2 hidden scrollbar argument");
    }

    private static void TestWebViewPageBridge()
    {
        Color dark;
        AssertEqual(true, WebViewPageBridge.TryParseBackgroundMessage("wrs-bg:#1d1d1d", out dark), "valid page background message");
        AssertEqual(Color.FromArgb(29, 29, 29), dark, "parsed page background color");
        Color invalid;
        AssertEqual(false, WebViewPageBridge.TryParseBackgroundMessage("wrs-bg:red", out invalid), "invalid page background message");
        Color untrusted;
        AssertEqual(false, WebViewPageBridge.TryParseBackgroundMessage("other:#ffffff", out untrusted), "untrusted page message");
    }

    private static void TestNavigationPolicy()
    {
        AssertEqual(true, NavigationPolicy.IsAllowed("https://weread.qq.com/web/shelf"), "weread host");
        AssertEqual(true, NavigationPolicy.IsAllowed("https://qq.com/"), "qq apex host");
        AssertEqual(true, NavigationPolicy.IsAllowed("https://sub.weread.qq.com/"), "weread subdomain");
        AssertEqual(true, NavigationPolicy.IsAllowed("https://open.weixin.qq.com/connect"), "weixin subdomain");
        AssertEqual(true, NavigationPolicy.IsAllowed("http://weread.qq.com/"), "plain http weread");
        AssertEqual(false, NavigationPolicy.IsAllowed("https://evil.qq.com/"), "unrelated qq subdomain");
        AssertEqual(false, NavigationPolicy.IsAllowed("https://qq.com.evil.com/"), "suffix spoof");
        AssertEqual(false, NavigationPolicy.IsAllowed("https://example.com/"), "external host");
        AssertEqual(false, NavigationPolicy.IsAllowed("javascript:alert(1)"), "script uri");
        AssertEqual(false, NavigationPolicy.IsAllowed("file:///C:/secret.txt"), "file uri");
        AssertEqual(false, NavigationPolicy.IsAllowed((string)null), "null string");
        AssertEqual(false, NavigationPolicy.IsAllowed((Uri)null), "null uri");
    }

    private static void TestWindowResizePolicy()
    {
        Size size = new Size(400, 600);
        AssertEqual(NativeMethods.HtTopLeft, WindowResizePolicy.GetHit(new Point(0, 0), size, 6), "top-left corner");
        AssertEqual(NativeMethods.HtTopRight, WindowResizePolicy.GetHit(new Point(399, 0), size, 6), "top-right corner");
        AssertEqual(NativeMethods.HtBottomLeft, WindowResizePolicy.GetHit(new Point(0, 599), size, 6), "bottom-left corner");
        AssertEqual(NativeMethods.HtBottomRight, WindowResizePolicy.GetHit(new Point(399, 599), size, 6), "bottom-right corner");
        AssertEqual(NativeMethods.HtLeft, WindowResizePolicy.GetHit(new Point(6, 300), size, 6), "left edge");
        AssertEqual(NativeMethods.HtRight, WindowResizePolicy.GetHit(new Point(394, 300), size, 6), "right edge");
        AssertEqual(NativeMethods.HtTop, WindowResizePolicy.GetHit(new Point(200, 6), size, 6), "top edge");
        AssertEqual(NativeMethods.HtBottom, WindowResizePolicy.GetHit(new Point(200, 594), size, 6), "bottom edge");
        AssertEqual(NativeMethods.HtClient, WindowResizePolicy.GetHit(new Point(200, 300), size, 6), "client area");
        AssertEqual(NativeMethods.HtLeft, WindowResizePolicy.GetHit(new Point(12, 300), size, 12), "scaled left edge");
        AssertEqual(NativeMethods.HtClient, WindowResizePolicy.GetHit(new Point(13, 300), size, 12), "scaled client area");
    }

    private static void TestWindowStyles()
    {
        int style = WindowStyles.AddResizable(0);
        AssertEqual(NativeMethods.WsThickFrame, style & NativeMethods.WsThickFrame, "resizable window style");
    }

    private static void TestOpacityPolicy()
    {
        AssertEqual(80, OpacityPolicy.Next(100), "cycle from 100");
        AssertEqual(80, OpacityPolicy.Next(95), "cycle from 95");
        AssertEqual(60, OpacityPolicy.Next(80), "cycle from 80");
        AssertEqual(60, OpacityPolicy.Next(65), "cycle from 65");
        AssertEqual(40, OpacityPolicy.Next(60), "cycle from 60");
        AssertEqual(100, OpacityPolicy.Next(40), "cycle from 40");
        AssertEqual(100, OpacityPolicy.Next(30), "cycle from minimum");
        AssertEqual(30, OpacityPolicy.Clamp(10), "clamp minimum");
        AssertEqual(100, OpacityPolicy.Clamp(150), "clamp maximum");
        AssertEqual(75, OpacityPolicy.Clamp(75), "clamp inside range");
    }

    private static void TestMainFormLayout(string testDirectory)
    {
        using (MainForm form = CreateMainForm(testDirectory, "layout", autoHideToolbar: false))
        {
            form.Show();
            Application.DoEvents();

            int expectedToolbarHeight = (int)Math.Round(36 * (form.DeviceDpi / 96.0));
            int expectedMaskWidth = (int)Math.Round(12 * (form.DeviceDpi / 96.0));

            AssertEqual(form.ClientRectangle, form.WebViewControl.Bounds, "webview fills client area");
            AssertEqual(form.ClientSize.Width, form.ToolbarControl.Bounds.Width, "toolbar spans window width");
            AssertEqual(expectedToolbarHeight, form.ToolbarControl.Bounds.Height, "toolbar height");
            AssertEqual(0, form.ToolbarControl.Bounds.Y, "toolbar pinned to top");
            AssertEqual(form.ClientSize.Width - expectedMaskWidth, form.ScrollbarMaskControl.Bounds.X, "mask horizontal position");
            AssertEqual(expectedMaskWidth, form.ScrollbarMaskControl.Bounds.Width, "mask width");
            AssertEqual(form.ClientSize.Height, form.ScrollbarMaskControl.Bounds.Height, "mask height");

            AssertEqual(0, form.Controls.GetChildIndex(form.ToolbarControl), "toolbar front-most");
            AssertEqual(1, form.Controls.GetChildIndex(form.ErrorPanelControl), "error panel above mask");
            AssertEqual(2, form.Controls.GetChildIndex(form.ScrollbarMaskControl), "mask above webview");
            AssertEqual(3, form.Controls.GetChildIndex(form.WebViewControl), "webview back-most");

            form.SetToolbarVisible(false);
            Application.DoEvents();
            AssertEqual(form.ClientRectangle, form.WebViewControl.Bounds, "webview unchanged after hiding toolbar");
            AssertEqual(false, form.IsToolbarVisible, "toolbar hidden");

            form.SetToolbarVisible(true);
            Application.DoEvents();
            AssertEqual(form.ClientRectangle, form.WebViewControl.Bounds, "webview unchanged after showing toolbar");
            AssertEqual(true, form.IsToolbarVisible, "toolbar shown");

            form.SetToolbarVisible(false);
            form.SetToolbarVisible(true);
            Application.DoEvents();
            AssertEqual(form.ClientRectangle, form.WebViewControl.Bounds, "webview unchanged after repeated toggles");
            AssertEqual(0, form.Controls.GetChildIndex(form.ToolbarControl), "toolbar still front-most after toggles");
            AssertEqual(3, form.Controls.GetChildIndex(form.WebViewControl), "webview still back-most after toggles");
        }
    }

    private static void TestToolbarAutoHideIgnoresToolbarFocus(string testDirectory)
    {
        using (MainForm form = CreateMainForm(testDirectory, "auto-hide", autoHideToolbar: true))
        {
            form.Show();
            Application.DoEvents();
            form.SetToolbarVisible(true);
            form.FocusOpacitySlider();
            Application.DoEvents();
            AssertEqual(true, form.IsOpacitySliderFocused, "slider takes focus");

            Point outsideCursor = new Point(-5000, -5000);
            form.EvaluateToolbar(outsideCursor, DateTime.UtcNow.AddSeconds(5));

            AssertEqual(false, form.IsToolbarVisible, "toolbar hides even when a toolbar control has focus");
        }
    }

    private static MainForm CreateMainForm(string testDirectory, string name, bool autoHideToolbar)
    {
        string path = Path.Combine(testDirectory, name + ".json");
        SettingsStore store = new SettingsStore(path);
        AppSettings settings = AppSettings.CreateDefault();
        settings.AlwaysOnTop = false;
        settings.AutoHideToolbar = autoHideToolbar;
        settings.GlobalHotkeysEnabled = false;
        store.Save(settings);
        return new MainForm(store);
    }

    private static void AssertEqual<T>(T expected, T actual, string name)
    {
        if (!Equals(expected, actual))
        {
            throw new InvalidOperationException(string.Format("Assertion failed for {0}: expected {1}, actual {2}.", name, expected, actual));
        }
    }
}
