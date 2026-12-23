using System;
using System.IO;

namespace NightscoutTrayWatcher.Services
{
    internal static class FileLogger
    {
        private static readonly object SyncLock = new();

        public static string AppDataDirectory { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NightscoutTrayWatcher");

        public static string LogFilePath { get; } = Path.Combine(AppDataDirectory, "app.log");

        public static void Info(string message) => Write("INFO", message);

        public static void Error(string message, Exception? exception = null)
        {
            string text = exception == null ? message : $"{message} | {exception.GetType().Name}: {exception.Message}";
            Write("ERROR", text);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (SyncLock)
                {
                    Directory.CreateDirectory(AppDataDirectory);
                    string line = $"{DateTimeOffset.UtcNow:o} [{level}] {message}{Environment.NewLine}";
                    File.AppendAllText(LogFilePath, line);
                }
            }
            catch
            {
                // Logging must never crash the tray application.
            }
        }
    }
}
