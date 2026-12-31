using System;
using System.IO;
using System.Text;

namespace WeReadTiny
{
    internal static class AppLog
    {
        private static readonly object SyncRoot = new object();

        internal static void Write(Exception exception)
        {
            if (exception != null)
            {
                Write(exception.ToString());
            }
        }

        internal static void Write(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            try
            {
                string path = AppPaths.LogPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + Environment.NewLine;
                lock (SyncRoot)
                {
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // Logging must never take the application down.
            }
        }
    }
}
