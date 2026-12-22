using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace ImeRightShow
{
    internal sealed class AppSettings
    {
        private static readonly string SettingsDirectory =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ImeRightShow");

        private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

        public AppSettings()
        {
        }

        public string? TargetScreenDevice { get; set; }

        public int? CustomX { get; set; }

        public int? CustomY { get; set; }

        internal static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch
            {
                // A damaged settings file should not prevent the indicator from starting.
            }

            return new AppSettings();
        }

        internal void Save()
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch
            {
                // Position persistence is optional.
            }
        }

        internal static bool IsStartupEnabled()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run",
                    false);
                return key?.GetValue("ImeRightShow") is string value && value.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        internal static void SetStartupEnabled(bool enabled)
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                true);

            if (key == null)
            {
                return;
            }

            if (enabled)
            {
                string? processPath = Process.GetCurrentProcess().MainModule?.FileName;
                string executable = string.IsNullOrEmpty(processPath)
                    ? Path.Combine(AppContext.BaseDirectory, "ImeRightShow.exe")
                    : processPath;
                key.SetValue("ImeRightShow", "\"" + executable + "\"");
            }
            else
            {
                key.DeleteValue("ImeRightShow", false);
            }
        }
    }
}
