using System;
using System.IO;

namespace WinMonitor.AgentService
{
    public static class Logger
    {
        private static readonly object _lock = new object();

        public static void Log(string message)
        {
            try
            {
                lock (_lock)
                {
                    var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                    if (!Directory.Exists(logDir))
                        Directory.CreateDirectory(logDir);

                    var logFile = Path.Combine(logDir, DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                    var line = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}{2}",
                        DateTime.Now, message, Environment.NewLine);
                    File.AppendAllText(logFile, line);
                }
            }
            catch { }
        }
    }
}
