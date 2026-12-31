using Microsoft.Web.WebView2.Core;

namespace WeReadTiny
{
    internal static class WebViewEnvironment
    {
        internal const string BrowserArguments = "--hide-scrollbars";

        internal static CoreWebView2EnvironmentOptions CreateOptions()
        {
            return new CoreWebView2EnvironmentOptions
            {
                AdditionalBrowserArguments = BrowserArguments
            };
        }
    }
}
