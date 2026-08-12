using System;
using System.IO;

namespace SessionUnlockerForRoblox
{
    internal sealed class AppSettings
    {
        private static readonly string SettingsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SessionUnlockerForRoblox");

        private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.txt");

        public string RobloxExecutablePath { get; set; }
        public string LaunchArguments { get; set; }
        public bool AutoLaunchAfterUnlock { get; set; }

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings
            {
                RobloxExecutablePath = string.Empty,
                LaunchArguments = "--app --rloc ko_kr --gloc ko_kr",
                AutoLaunchAfterUnlock = true
            };

            try
            {
                if (!File.Exists(SettingsPath))
                    return settings;

                foreach (string rawLine in File.ReadAllLines(SettingsPath))
                {
                    int separator = rawLine.IndexOf('=');
                    if (separator <= 0)
                        continue;

                    string key = rawLine.Substring(0, separator).Trim();
                    string value = rawLine.Substring(separator + 1);

                    if (key.Equals("RobloxExecutablePath", StringComparison.OrdinalIgnoreCase))
                        settings.RobloxExecutablePath = value;
                    else if (key.Equals("LaunchArguments", StringComparison.OrdinalIgnoreCase))
                        settings.LaunchArguments = value;
                    else if (key.Equals("AutoLaunchAfterUnlock", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(value, out parsed))
                            settings.AutoLaunchAfterUnlock = parsed;
                    }
                }
            }
            catch
            {
                // 설정 파일 문제는 프로그램 실행을 막지 않는다.
            }

            return settings;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                File.WriteAllLines(SettingsPath, new[]
                {
                    "RobloxExecutablePath=" + (RobloxExecutablePath ?? string.Empty),
                    "LaunchArguments=" + (LaunchArguments ?? string.Empty),
                    "AutoLaunchAfterUnlock=" + AutoLaunchAfterUnlock
                });
            }
            catch
            {
                // 설정 저장 실패는 핵심 기능과 무관하므로 무시한다.
            }
        }
    }
}
