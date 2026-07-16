using System;
using System.IO;
using System.Text.Json;

namespace Caffeine
{
    /// <summary>User-configurable preferences, persisted as JSON under %APPDATA%\Caffeine.</summary>
    public sealed class AppSettings
    {
        public bool StartWithWindows { get; set; }
        public bool ActivateOnLaunch { get; set; }
        public bool KeepDisplayOn { get; set; } = true;

        /// <summary>Default timeout in minutes applied on manual toggle / launch. 0 = indefinite.</summary>
        public int DefaultTimeoutMinutes { get; set; } = 0;

        private static string SettingsDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Caffeine");

        private static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                    if (loaded != null)
                    {
                        return loaded;
                    }
                }
            }
            catch
            {
                // Corrupt/unreadable settings file -> fall back to defaults rather than crash.
            }

            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch
            {
                // Best-effort persistence only; ignore IO failures (locked-down environments, etc.).
            }
        }

        public AppSettings Clone() => new()
        {
            StartWithWindows = StartWithWindows,
            ActivateOnLaunch = ActivateOnLaunch,
            KeepDisplayOn = KeepDisplayOn,
            DefaultTimeoutMinutes = DefaultTimeoutMinutes
        };
    }
}
