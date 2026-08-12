using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace SessionUnlockerForRoblox
{
    internal static class RobloxExecutableLocator
    {
        internal const string ExpectedFileName = "RobloxPlayerBeta.exe";

        public static string FindBestCandidate()
        {
            List<string> candidates = new List<string>();

            AddFromRegistry(candidates, Registry.CurrentUser, @"Software\Classes\roblox-player\shell\open\command");
            AddFromRegistry(candidates, Registry.ClassesRoot, @"roblox-player\shell\open\command");

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            AddVersionFolderCandidates(candidates, Path.Combine(localAppData, "Roblox", "Versions"));

            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrWhiteSpace(programFilesX86))
                AddVersionFolderCandidates(candidates, Path.Combine(programFilesX86, "Roblox", "Versions"));

            string best = null;
            DateTime bestWrite = DateTime.MinValue;

            foreach (string candidate in candidates)
            {
                if (!IsValid(candidate))
                    continue;

                DateTime write;
                try { write = File.GetLastWriteTimeUtc(candidate); }
                catch { write = DateTime.MinValue; }

                if (best == null || write > bestWrite)
                {
                    best = candidate;
                    bestWrite = write;
                }
            }

            return best;
        }

        public static bool IsValid(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                return File.Exists(path) &&
                    string.Equals(Path.GetFileName(path), ExpectedFileName, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static void AddFromRegistry(List<string> candidates, RegistryKey root, string subKey)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKey))
                {
                    if (key == null)
                        return;

                    string command = key.GetValue(null) as string;
                    string path = ExtractExecutablePath(command);
                    if (!string.IsNullOrWhiteSpace(path))
                        candidates.Add(path);
                }
            }
            catch
            {
            }
        }

        private static string ExtractExecutablePath(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return null;

            command = Environment.ExpandEnvironmentVariables(command.Trim());

            if (command.StartsWith("\"", StringComparison.Ordinal))
            {
                int end = command.IndexOf('"', 1);
                if (end > 1)
                    return command.Substring(1, end - 1);
            }

            int exeIndex = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIndex >= 0)
                return command.Substring(0, exeIndex + 4).Trim();

            return null;
        }

        private static void AddVersionFolderCandidates(List<string> candidates, string versionsRoot)
        {
            try
            {
                if (!Directory.Exists(versionsRoot))
                    return;

                foreach (string directory in Directory.GetDirectories(versionsRoot, "version-*"))
                {
                    string path = Path.Combine(directory, ExpectedFileName);
                    if (File.Exists(path))
                        candidates.Add(path);
                }
            }
            catch
            {
            }
        }
    }
}
