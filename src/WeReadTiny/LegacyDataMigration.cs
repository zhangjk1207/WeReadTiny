using System;
using System.IO;

namespace WeReadTiny
{
    internal static class LegacyDataMigration
    {
        private const string SettingsFileName = "settings.json";
        private const string WebView2FolderName = "WebView2";

        internal static void MigrateIfNeeded()
        {
            Migrate(AppPaths.LegacyRootDirectory, AppPaths.RootDirectory);
        }

        internal static bool Migrate(string legacyRoot, string currentRoot)
        {
            try
            {
                if (string.IsNullOrEmpty(legacyRoot) || string.IsNullOrEmpty(currentRoot))
                {
                    return false;
                }

                if (string.Equals(Path.GetFullPath(legacyRoot), Path.GetFullPath(currentRoot), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (!Directory.Exists(legacyRoot))
                {
                    return false;
                }

                bool migrated = MoveFileIfMissing(
                    Path.Combine(legacyRoot, SettingsFileName),
                    Path.Combine(currentRoot, SettingsFileName));
                migrated |= MoveDirectoryIfMissing(
                    Path.Combine(legacyRoot, WebView2FolderName),
                    Path.Combine(currentRoot, WebView2FolderName));

                if (Directory.Exists(legacyRoot) && Directory.GetFileSystemEntries(legacyRoot).Length == 0)
                {
                    Directory.Delete(legacyRoot);
                }

                return migrated;
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
                return false;
            }
        }

        private static bool MoveFileIfMissing(string source, string destination)
        {
            if (!File.Exists(source) || File.Exists(destination))
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Move(source, destination);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static bool MoveDirectoryIfMissing(string source, string destination)
        {
            if (!Directory.Exists(source) || Directory.Exists(destination))
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                Directory.Move(source, destination);
                return true;
            }
            catch (IOException)
            {
                return TryCopyDirectory(source, destination);
            }
            catch (UnauthorizedAccessException)
            {
                return TryCopyDirectory(source, destination);
            }
        }

        private static bool TryCopyDirectory(string source, string destination)
        {
            try
            {
                CopyDirectory(source, destination);
                return true;
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
                return false;
            }
        }

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            }

            foreach (string directory in Directory.GetDirectories(source))
            {
                CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
            }
        }
    }
}
