// VpnWifiShare - lightweight diagnostic log.
// Derived from Share VPN for Windows (Copyright (c) 2026 plaipa, MIT License; see LICENSE).
// Passwords and hotspot credentials are never written to the log.
using System;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace ShareVPN
{
    public static class Log
    {
        static readonly object Sync = new object();
        const long MaxBytes = 512 * 1024;

        public static bool Enabled { get { return Settings.Get("logging", "1") == "1"; } }

        public static string FilePath
        {
            get
            {
                string dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VpnWifiShare");
                return System.IO.Path.Combine(dir, "VpnWifiShare.log");
            }
        }

        public static void Info(string message) { Write("INFO", message); }
        public static void Warn(string message) { Write("WARN", message); }
        public static void Error(string message) { Write("ERROR", message); }

        public static void Write(string level, string message)
        {
            if (!Enabled) return;
            try
            {
                lock (Sync)
                {
                    string path = FilePath;
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                    if (!File.Exists(path))
                    {
                        // Carry over the 1.1.x log on first run after the rename.
                        string legacy = System.IO.Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                            "TailsShare", "TailsShare.log");
                        try { if (File.Exists(legacy)) File.Copy(legacy, path); } catch (Exception) { }
                    }
                    var fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > MaxBytes)
                    {
                        string old = path + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(path, old);
                    }
                    string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + level + "] " + message + Environment.NewLine;
                    File.AppendAllText(path, line, new UTF8Encoding(false));
                }
            }
            catch (Exception) { } // logging must never prevent sharing from working
        }

        public static void Exception(Exception e)
        {
            if (!Enabled) return;
            var agg = e as AggregateException;
            if (agg != null) e = agg.Flatten().InnerException ?? e;
            Error(e.GetType().Name + ": " + e.Message);
            if (!string.IsNullOrEmpty(e.StackTrace))
                Write("TRACE", e.StackTrace.Replace("\r", "").Replace("\n", " | "));
        }
    }
}
