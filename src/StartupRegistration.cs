using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Headroom
{
    // Starts Headroom at sign-in via the per-user Run key.
    //
    // The per-user key needs no admin rights and is removed with the user profile.
    // Disabling the entry in Task Manager keeps the Run value and is not detected here.
    static class StartupRegistration
    {
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "Headroom";

        // Quoting matters: the executable commonly sits under a path containing
        // spaces, and an unquoted Run value is parsed at the first space.
        public static string CommandFor(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath)) return null;
            return "\"" + exePath.Trim('"') + "\"";
        }

        public static bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    return key.GetValue(ValueName) != null;
                }
            }
            catch (Exception ex)
            {
                DebugLog.Write("startup-error.txt", "read: " + ex);
                return false;
            }
        }

        // Returns whether the app is registered afterwards.
        public static bool Apply(bool enabled)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (enabled)
                    {
                        key.SetValue(ValueName, CommandFor(Application.ExecutablePath), RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                DebugLog.Write("startup-error.txt", (enabled ? "enable: " : "disable: ") + ex);
            }
            return IsEnabled();
        }

        // The registered path goes stale when the portable exe is moved. Called
        // at startup so the entry keeps pointing at wherever the exe now lives.
        public static void RefreshPathIfRegistered()
        {
            try
            {
                if (!IsEnabled()) return;
                string expected = CommandFor(Application.ExecutablePath);
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    string current = key.GetValue(ValueName) as string;
                    if (!string.Equals(current, expected, StringComparison.OrdinalIgnoreCase))
                        key.SetValue(ValueName, expected, RegistryValueKind.String);
                }
            }
            catch (Exception ex)
            {
                DebugLog.Write("startup-error.txt", "refresh: " + ex);
            }
        }
    }
}
