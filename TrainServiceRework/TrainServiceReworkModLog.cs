// File: TrainServiceReworkModLog.cs
//
// Own log file (Grundregeln, section 6):
// ...\AppData\LocalLow\Altfuture\Derail Valley\TrainServiceRework.log – at game start the old file becomes
// TrainServiceRework-prev.log. Every message still goes to the Player.log as well (Main.Log* → Debug.Log*).

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace TrainServiceRework
{
    internal static class ModLog
    {
        private const string FileName = "TrainServiceRework.log";
        private const string PrevFileName = "TrainServiceRework-prev.log";

        private static readonly object sync = new object();
        private static StreamWriter? writer;
        private static bool rotated;
        private static bool failed;
        private static string? directory;

        private static string Directory
        {
            get
            {
                if (directory == null)
                {
                    try { directory = Application.persistentDataPath; }
                    catch { directory = string.Empty; }
                }

                return directory;
            }
        }

        public static string FilePath => Path.Combine(Directory, FileName);
        public static string PrevFilePath => Path.Combine(Directory, PrevFileName);

        /// <summary>Switches the own log file on / off (setting "Own log file").</summary>
        public static void SetEnabled(bool enabled)
        {
            if (enabled)
                Open();
            else
                Close();
        }

        public static void Write(string level, string message)
        {
            lock (sync)
            {
                if (writer == null)
                    return;

                try
                {
                    writer.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {level}{message}");
                }
                catch (Exception)
                {
                    failed = true;
                    CloseUnlocked();
                }
            }
        }

        private static void Open()
        {
            lock (sync)
            {
                if (writer != null || failed || Directory.Length == 0)
                    return;

                try
                {
                    string path = FilePath;

                    // once per game start: keep the previous session as -prev.log
                    if (!rotated)
                    {
                        rotated = true;

                        if (File.Exists(path))
                        {
                            string prev = PrevFilePath;

                            if (File.Exists(prev))
                                File.Delete(prev);

                            File.Move(path, prev);
                        }
                    }

                    FileStream stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
                    writer.WriteLine($"===== TrainServiceRework log – {DateTime.Now:yyyy-MM-dd HH:mm:ss} =====");
                }
                catch (Exception ex)
                {
                    failed = true;
                    CloseUnlocked();
                    UnityEngine.Debug.LogWarning("[TrainServiceRework] own log file not available: " + ex.Message);
                }
            }
        }

        public static void Close()
        {
            lock (sync)
                CloseUnlocked();
        }

        private static void CloseUnlocked()
        {
            try
            {
                writer?.Dispose();
            }
            catch (Exception)
            {
                // nothing to do
            }

            writer = null;
        }
    }
}
