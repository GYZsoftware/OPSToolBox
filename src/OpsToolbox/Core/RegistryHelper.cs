using Microsoft.Win32;
using System;
using System.Linq;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Helper for reading/writing registry values (requires an elevated process for HKLM).
    /// </summary>
    public static class RegistryHelper
    {
        public static void SetDword(string hive, string subKey, string name, int value)
        {
            using (var root = OpenRootKey(hive))
            using (var sub = root.CreateSubKey(subKey))
            {
                sub.SetValue(name, value, RegistryValueKind.DWord);
            }
        }

        public static void SetString(string hive, string subKey, string name, string value)
        {
            using (var root = OpenRootKey(hive))
            using (var sub = root.CreateSubKey(subKey))
            {
                sub.SetValue(name, value, RegistryValueKind.String);
            }
        }

        public static void SetBinary(string hive, string subKey, string name, byte[] value)
        {
            using (var root = OpenRootKey(hive))
            using (var sub = root.CreateSubKey(subKey))
            {
                sub.SetValue(name, value, RegistryValueKind.Binary);
            }
        }

        public static string GetString(string hive, string subKey, string name)
        {
            using (var root = OpenRootKey(hive))
            using (var sub = root.OpenSubKey(subKey, false))
            {
                return sub?.GetValue(name) as string;
            }
        }

        public static int? GetDword(string hive, string subKey, string name)
        {
            using (var root = OpenRootKey(hive))
            using (var sub = root.OpenSubKey(subKey, false))
            {
                object value = sub?.GetValue(name);
                if (value is int i) return i;
                return null;
            }
        }

        /// <summary>
        /// Returns true when the value name exists under the given key (case-insensitive).
        /// </summary>
        public static bool ValueExists(string hive, string subKey, string name)
        {
            using (var root = OpenRootKey(hive))
            using (var sub = root.OpenSubKey(subKey, false))
            {
                return sub != null && sub.GetValueNames()
                    .Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            }
        }

        private static RegistryKey OpenRootKey(string hive)
        {
            switch (hive.ToUpperInvariant())
            {
                case "HKEY_LOCAL_MACHINE":
                case "HKLM":
                    return Registry.LocalMachine.CreateSubKey(string.Empty);
                case "HKEY_CURRENT_USER":
                case "HKCU":
                    return Registry.CurrentUser.CreateSubKey(string.Empty);
                case "HKEY_USERS":
                    return Registry.Users.CreateSubKey(string.Empty);
                case "HKEY_CLASSES_ROOT":
                    return Registry.ClassesRoot.CreateSubKey(string.Empty);
                default:
                    throw new ArgumentException("Unknown registry hive: " + hive);
            }
        }
    }
}
