using System;
using System.IO;

namespace WeReadTiny
{
    internal static class AppPaths
    {
        private const string ApplicationFolderName = "WeReadTiny";
        private const string LegacyApplicationFolderName = "WeReadStealth";

        internal static string RootDirectory
        {
            get { return Path.Combine(LocalApplicationData, ApplicationFolderName); }
        }

        internal static string LegacyRootDirectory
        {
            get { return Path.Combine(LocalApplicationData, LegacyApplicationFolderName); }
        }

        internal static string SettingsPath
        {
            get { return Path.Combine(RootDirectory, "settings.json"); }
        }

        internal static string WebView2UserDataFolder
        {
            get { return Path.Combine(RootDirectory, "WebView2"); }
        }

        internal static string LogPath
        {
            get { return Path.Combine(RootDirectory, "error.log"); }
        }

        private static string LocalApplicationData
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); }
        }
    }
}
