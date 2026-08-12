using System;
using System.IO;

namespace TfsTool.TfsService.Services
{
    public static class FileLogger
    {
        private static readonly string LogDirectory;
        private static readonly object Lock = new object();

        static FileLogger()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            LogDirectory = Path.Combine(baseDir, "logs");
            Directory.CreateDirectory(LogDirectory);
        }

        public static void Log(string level, string message)
        {
            var now = DateTime.Now;
            var logFile = Path.Combine(LogDirectory, $"tfssvc-{now:yyyyMMdd}.log");
            var line = $"[{now:HH:mm:ss}] [{level}] {message}";

            lock (Lock)
            {
                File.AppendAllText(logFile, line + Environment.NewLine);
            }
        }

        public static void Info(string message) => Log("INFO", message);
        public static void Warn(string message) => Log("WARN", message);
        public static void Error(string message) => Log("ERROR", message);
        public static void Error(string message, Exception ex) => Log("ERROR", $"{message}{Environment.NewLine}{ex}");
    }
}
