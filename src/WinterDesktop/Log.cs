using System;
using System.IO;

namespace WinterDesktop
{
    internal static class Log
    {
        private static readonly object lockObj = new object();
        private static string logPath;
        private static bool initialized;
        private const long MaxSizeBytes = 512 * 1024; // 512 KB

        internal static void Init()
        {
            if (initialized) return;
            lock (lockObj)
            {
                if (initialized) return;
                try
                {
                    var dir = Path.GetDirectoryName(Preferences.FilePath);
                    Directory.CreateDirectory(dir);
                    logPath = Path.Combine(dir, "snowlit.log");

                    // Clean-exit marker semantics: the marker is written ONLY on a normal exit.
                    // If it is missing while a log exists, the previous session ended abnormally.
                    string markerFile = Path.Combine(dir, ".clean_exit");
                    bool abnormalLastTime = File.Exists(logPath) && !File.Exists(markerFile);
                    try { if (File.Exists(markerFile)) File.Delete(markerFile); } catch { }

                    WriteRaw("INFO", "=== сеанс начат (pid " + System.Diagnostics.Process.GetCurrentProcess().Id + ") ===");
                    if (abnormalLastTime)
                        WriteRaw("WARN", "предыдущий сеанс завершился аварийно");
                    initialized = true;
                }
                catch
                {
                    // Logging must never crash the app
                }
            }
        }

        internal static void Info(string message) => WriteRaw("INFO", message);
        internal static void Warn(string message) => WriteRaw("WARN", message);
        internal static void Error(string message, Exception ex = null) => WriteRaw("ERROR", message + (ex != null ? ": " + ex.ToString() : ""));

        private static void WriteRaw(string level, string message)
        {
            if (!initialized) return;
            lock (lockObj)
            {
                try
                {
                    var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}{Environment.NewLine}";

                    // Rotate if needed
                    if (File.Exists(logPath))
                    {
                        var info = new FileInfo(logPath);
                        if (info.Length > MaxSizeBytes)
                        {
                            try
                            {
                                File.Replace(logPath, logPath + ".old", null);
                            }
                            catch { /* ignore rotation errors */ }
                        }
                    }

                    File.AppendAllText(logPath, line);
                }
                catch
                {
                    // Never throw from logging
                }
            }
        }

        internal static void MarkCleanExit()
        {
            lock (lockObj)
            {
                try
                {
                    var dir = Path.GetDirectoryName(Preferences.FilePath);
                    File.WriteAllText(Path.Combine(dir, ".clean_exit"), DateTime.Now.ToString("o"));
                }
                catch { /* ignore */ }
            }
        }
    }
}