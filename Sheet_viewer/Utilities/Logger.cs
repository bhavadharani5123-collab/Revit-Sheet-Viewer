using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Serilog
{
    /// <summary>
    /// Self-contained, zero-dependency drop-in logger for Sheet Viewer.
    /// Completely avoids runtime Serilog assembly conflicts and MissingMethodException in Revit.
    /// </summary>
    public static class Log
    {
        private static readonly object _lock = new object();
        private static string? _logFilePath;

        static Log()
        {
            Initialize();
        }

        public static void Initialize()
        {
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "JSE",
                    "SheetViewer");

                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                _logFilePath = Path.Combine(dir, $"sheetviewer_{DateTime.Now:yyyyMMdd}.log");
            }
            catch
            {
                // Silently ignore folder creation errors
            }
        }

        public static void Information(string message, params object[] args) => Write("INFO", message, null, args);
        public static void Debug(string message, params object[] args) => Write("DEBUG", message, null, args);
        public static void Warning(string message, params object[] args) => Write("WARN", message, null, args);
        public static void Warning(Exception? ex, string message, params object[] args) => Write("WARN", message, ex, args);
        public static void Error(string message, params object[] args) => Write("ERROR", message, null, args);
        public static void Error(Exception? ex, string message, params object[] args) => Write("ERROR", message, ex, args);
        public static void Fatal(string message, params object[] args) => Write("FATAL", message, null, args);
        public static void Fatal(Exception? ex, string message, params object[] args) => Write("FATAL", message, ex, args);

        public static void CloseAndFlush()
        {
            // Flush is immediate upon writing
        }

        private static void Write(string level, string template, Exception? ex, object[] args)
        {
            try
            {
                if (string.IsNullOrEmpty(_logFilePath))
                {
                    Initialize();
                }

                if (string.IsNullOrEmpty(_logFilePath)) return;

                string formattedMessage = template;
                if (args != null && args.Length > 0)
                {
                    formattedMessage = FormatTemplate(template, args);
                }

                if (ex != null)
                {
                    formattedMessage += $" | Exception: {ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex.StackTrace}";
                }

                string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {formattedMessage}{Environment.NewLine}";

                lock (_lock)
                {
                    File.AppendAllText(_logFilePath, line);
                }
            }
            catch
            {
                // Never allow logging failures to crash Revit
            }
        }

        private static string FormatTemplate(string template, object[] args)
        {
            try
            {
                int index = 0;
                // Replaces Serilog style tokens {NamedProp} with standard {0}, {1} etc.
                string indexedFormat = Regex.Replace(template, @"\{[a-zA-Z0-9_]+\}", _ => "{" + (index++) + "}");
                return string.Format(indexedFormat, args);
            }
            catch
            {
                return template + " [" + string.Join(", ", args) + "]";
            }
        }
    }
}
