using System;
using System.Diagnostics;

namespace WeReadStealth
{
    internal static class NavigationPolicy
    {
        internal static readonly Uri HomeUri = new Uri("https://weread.qq.com/");

        private static readonly string[] AllowedHostNames = { "qq.com" };
        private static readonly string[] AllowedHostSuffixes = { "weread.qq.com", "weixin.qq.com" };

        internal static bool IsAllowed(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) && IsAllowed(uri);
        }

        internal static bool IsAllowed(Uri uri)
        {
            if (uri == null)
            {
                return false;
            }

            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            {
                return false;
            }

            string host = uri.Host;
            foreach (string name in AllowedHostNames)
            {
                if (string.Equals(host, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            foreach (string suffix in AllowedHostSuffixes)
            {
                if (string.Equals(host, suffix, StringComparison.OrdinalIgnoreCase)
                    || host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        internal static void OpenExternal(string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri))
            {
                return;
            }

            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
            }
        }
    }
}
