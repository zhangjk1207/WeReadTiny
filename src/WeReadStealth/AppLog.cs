using System;
using System.IO;
using System.Text;

namespace WeReadStealth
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
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WeReadStealth");
                Directory.CreateDirectory(directory);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + Environment.NewLine;
                lock (SyncRoot)
                {
                    File.AppendAllText(Path.Combine(directory, "error.log"), line, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // Logging must never take the application down.
            }
        }
    }
}
