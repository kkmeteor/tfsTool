using System.Collections.Concurrent;
using System.Text;

namespace TfsTool.Web.Services
{
    public class FileLoggerProvider : ILoggerProvider
    {
        private readonly string _categoryPrefix;
        private readonly ConcurrentDictionary<string, FileLogger> _loggers = new();

        public FileLoggerProvider(string categoryPrefix = "")
        {
            _categoryPrefix = categoryPrefix;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return _loggers.GetOrAdd(categoryName, name => new FileLogger(name, _categoryPrefix));
        }

        public void Dispose()
        {
            _loggers.Clear();
        }
    }

    public class FileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly string _logDirectory;
        private static readonly object Lock = new();

        public FileLogger(string categoryName, string categoryPrefix = "")
        {
            _categoryName = string.IsNullOrEmpty(categoryPrefix)
                ? categoryName
                : $"{categoryPrefix}.{categoryName}";
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _logDirectory = Path.Combine(baseDir, "logs");
            Directory.CreateDirectory(_logDirectory);
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var now = DateTime.Now;
            var logFile = Path.Combine(_logDirectory, $"web-{now:yyyyMMdd}.log");
            var level = logLevel switch
            {
                LogLevel.Trace => "TRACE",
                LogLevel.Debug => "DEBUG",
                LogLevel.Information => "INFO",
                LogLevel.Warning => "WARN",
                LogLevel.Error => "ERROR",
                LogLevel.Critical => "FATAL",
                _ => "INFO"
            };
            var message = formatter(state, exception);
            var line = $"[{now:HH:mm:ss}] [{level}] [{_categoryName}] {message}";

            if (exception != null)
                line += $"{Environment.NewLine}{exception}";

            lock (Lock)
            {
                File.AppendAllText(logFile, line + Environment.NewLine, Encoding.UTF8);
            }
        }
    }
}