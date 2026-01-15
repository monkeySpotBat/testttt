using System;
using System.IO;
using System.Threading.Tasks;

namespace GeoMSpoofer.Helpers
{
    /// <summary>
    /// Logging-Helper für besseres Debugging und Monitoring
    /// </summary>
    public static class LoggingHelper
    {
        private static readonly string LogDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeoMSpoofer",
            "Logs");
        
        private static readonly string LogFilePath = Path.Combine(
            LogDirectory,
            $"spoofing_{DateTime.Now:yyyy-MM-dd}.log");

        static LoggingHelper()
        {
            // Ensure log directory exists
            if (!Directory.Exists(LogDirectory))
            {
                Directory.CreateDirectory(LogDirectory);
            }
        }

        /// <summary>
        /// Loggt eine Information
        /// </summary>
        public static void LogInfo(string message, string category = "INFO")
        {
            Log($"[{category}] {message}");
        }

        /// <summary>
        /// Loggt eine Warnung
        /// </summary>
        public static void LogWarning(string message, string category = "WARN")
        {
            Log($"[{category}] {message}");
        }

        /// <summary>
        /// Loggt einen Fehler
        /// </summary>
        public static void LogError(string message, Exception? ex = null, string category = "ERROR")
        {
            string errorMessage = $"[{category}] {message}";
            if (ex != null)
            {
                errorMessage += $"\nException: {ex.Message}\nStack Trace: {ex.StackTrace}";
            }
            Log(errorMessage);
        }

        /// <summary>
        /// Loggt eine Spoofing-Aktion
        /// </summary>
        public static void LogSpoofing(string action, string identifier, string oldValue = null, string newValue = null)
        {
            string message = $"[SPOOFING] {action} - {identifier}";
            if (!string.IsNullOrEmpty(oldValue))
            {
                message += $" | Old: {oldValue}";
            }
            if (!string.IsNullOrEmpty(newValue))
            {
                message += $" | New: {newValue}";
            }
            Log(message);
        }

        private static void Log(string message)
        {
            try
            {
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";
                
                // Write to file asynchronously to avoid blocking
                Task.Run(() =>
                {
                    try
                    {
                        File.AppendAllText(LogFilePath, logEntry + Environment.NewLine);
                    }
                    catch
                    {
                        // Silently fail if logging fails
                    }
                });
                
                // Also output to console in debug mode
                #if DEBUG
                System.Diagnostics.Debug.WriteLine(logEntry);
                #endif
            }
            catch
            {
                // Silently fail if logging fails
            }
        }

        /// <summary>
        /// Löscht alte Log-Dateien (älter als X Tage)
        /// </summary>
        public static void CleanOldLogs(int daysToKeep = 7)
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                    return;

                DateTime cutoffDate = DateTime.Now.AddDays(-daysToKeep);
                
                foreach (string file in Directory.GetFiles(LogDirectory, "*.log"))
                {
                    FileInfo fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        File.Delete(file);
                    }
                }
            }
            catch
            {
                // Silently fail
            }
        }
    }
}
