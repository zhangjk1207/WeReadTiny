using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace WeReadStealth
{
    internal sealed class WebViewHost : IDisposable
    {
        private readonly WebView2 _webView;
        private readonly Action<string> _showError;
        private readonly Action _hideError;
        private readonly Action<Color> _backgroundChanged;
        private bool _initialized;
        private bool _configured;
        private string _lastNavigationUri;

        internal WebViewHost(Action<string> showError, Action hideError, Action<Color> backgroundChanged)
        {
            _showError = showError ?? throw new ArgumentNullException(nameof(showError));
            _hideError = hideError ?? throw new ArgumentNullException(nameof(hideError));
            _backgroundChanged = backgroundChanged ?? throw new ArgumentNullException(nameof(backgroundChanged));
            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = Color.White
            };
        }

        internal WebView2 Control
        {
            get { return _webView; }
        }

        internal async Task InitializeOrReloadAsync()
        {
            _hideError();

            try
            {
                if (!_initialized)
                {
                    string userDataFolder = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "WeReadStealth",
                        "WebView2");
                    CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(
                        null,
                        userDataFolder,
                        WebViewEnvironment.CreateOptions());
                    await _webView.EnsureCoreWebView2Async(environment);
                    _initialized = true;
                }

                await ConfigureOnceAsync();
                _webView.CoreWebView2.Navigate(_lastNavigationUri ?? NavigationPolicy.HomeUri.AbsoluteUri);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                _showError("未检测到 Microsoft Edge WebView2 Runtime。请安装运行时后重试。");
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
                _showError("WebView2 加载失败：" + exception.Message);
            }
        }

        internal async Task GoHomeAsync()
        {
            try
            {
                if (!_initialized || _webView.CoreWebView2 == null)
                {
                    await InitializeOrReloadAsync();
                    return;
                }

                _hideError();
                _webView.CoreWebView2.Navigate(NavigationPolicy.HomeUri.AbsoluteUri);
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
                _showError("无法返回微信读书首页：" + exception.Message);
            }
        }

        public void Dispose()
        {
            _webView.Dispose();
        }

        private async Task ConfigureOnceAsync()
        {
            if (_configured)
            {
                return;
            }

            _configured = true;

            CoreWebView2 core = _webView.CoreWebView2;
            CoreWebView2Settings settings = core.Settings;
            settings.AreDevToolsEnabled = false;
            settings.IsStatusBarEnabled = false;
            settings.IsZoomControlEnabled = true;
            settings.AreDefaultScriptDialogsEnabled = true;
            settings.AreDefaultContextMenusEnabled = true;
            settings.IsWebMessageEnabled = true;

            core.WebMessageReceived += WebViewOnWebMessageReceived;
            core.NavigationStarting += WebViewOnNavigationStarting;
            core.NavigationCompleted += WebViewOnNavigationCompleted;
            core.NewWindowRequested += WebViewOnNewWindowRequested;
            core.ProcessFailed += WebViewOnProcessFailed;

            await core.AddScriptToExecuteOnDocumentCreatedAsync(WebViewPageBridge.BackgroundWatcherScript);
        }

        private void WebViewOnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs eventArgs)
        {
            string message;
            try
            {
                message = eventArgs.TryGetWebMessageAsString();
            }
            catch (ArgumentException)
            {
                return;
            }

            Color color;
            if (WebViewPageBridge.TryParseBackgroundMessage(message, out color))
            {
                _backgroundChanged(color);
            }
        }

        private void WebViewOnNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs eventArgs)
        {
            if (NavigationPolicy.IsAllowed(eventArgs.Uri))
            {
                _lastNavigationUri = eventArgs.Uri;
                return;
            }

            eventArgs.Cancel = true;
            NavigationPolicy.OpenExternal(eventArgs.Uri);
        }

        private void WebViewOnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs eventArgs)
        {
            if (eventArgs.IsSuccess)
            {
                _hideError();
            }
            else
            {
                _showError("微信读书加载失败，请检查网络后重试。错误：" + eventArgs.WebErrorStatus);
            }
        }

        private void WebViewOnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs eventArgs)
        {
            eventArgs.Handled = true;
            if (NavigationPolicy.IsAllowed(eventArgs.Uri))
            {
                _webView.CoreWebView2.Navigate(eventArgs.Uri);
            }
            else
            {
                NavigationPolicy.OpenExternal(eventArgs.Uri);
            }
        }

        private void WebViewOnProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs eventArgs)
        {
            _showError("网页进程意外退出，请点击重试。");
        }
    }
}
