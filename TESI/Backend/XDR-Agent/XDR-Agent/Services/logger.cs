using Microsoft.Extensions.Logging;

namespace CreatingCaptureFile
{
    public static class Log
    {
        public static void WriteLog(string msg, string type = "INFO")
        {
            var pathFile = "agent.log";
            var logBase = Environment.GetEnvironmentVariable("XDR_LOG_PATH") ?? "/var/log/XDR";
            var logFile = Path.Combine(logBase, pathFile);

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            string logMsg = $"[{type}] {timestamp} {msg}{Environment.NewLine}";

            File.AppendAllText(logFile, logMsg);
        }
    }
}

