using System;
using System.IO;
using System.Text;
using TaleWorlds.Library;

namespace Messenger
{
    internal static class Log
    {
        private static readonly object Sync = new object();
        private static string _path;
        private static bool _resolved;

        internal static void Info(string message) => Write("INFO", message, null);
        internal static void Error(string message, Exception exception = null) => Write("ERROR", message, exception);

        private static void Write(string level, string message, Exception exception)
        {
            try
            {
                var line = new StringBuilder()
                    .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                    .Append(" [").Append(level).Append("] ")
                    .Append(message);
                if (exception != null)
                {
                    line.AppendLine().Append(exception);
                }

                Debug.Print("[Messenger] " + line);
                lock (Sync)
                {
                    File.AppendAllText(GetPath(), line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
            }
        }

        private static string GetPath()
        {
            if (_resolved && !string.IsNullOrEmpty(_path))
            {
                return _path;
            }

            _resolved = true;
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Mount and Blade II Bannerlord", "Logs");
                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, "Messenger.log");
            }
            catch
            {
                _path = Path.Combine(Path.GetTempPath(), "Messenger.log");
            }

            return _path;
        }
    }
}
