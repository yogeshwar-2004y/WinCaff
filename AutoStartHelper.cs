using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace Caffeine
{
    /// <summary>
    /// Manages the per-user "Run at logon" registry entry:
    ///   HKCU\Software\Microsoft\Windows\CurrentVersion\Run
    /// No admin rights required; this is the standard, UAC-free way apps
    /// register themselves to start with Windows for the current user only.
    /// </summary>
    internal static class AutoStartHelper
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "Caffeine";

        public static void SetEnabled(bool enabled)
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                                      ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null)
            {
                return;
            }

            if (enabled)
            {
                string exePath = Environment.ProcessPath
                                  ?? Process.GetCurrentProcess().MainModule?.FileName
                                  ?? throw new InvalidOperationException("Unable to determine executable path.");

                key.SetValue(ValueName, $"\"{exePath}\"", RegistryValueKind.String);
            }
            else if (key.GetValue(ValueName) != null)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }

        public static bool IsEnabled()
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) != null;
        }
    }
}
