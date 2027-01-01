using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Writes per-user default-app associations (FileExts\...\UserChoice) with the legacy
    /// UserChoice hash that Windows 10 validates. The mixing algorithm matches the original
    /// UserChoice hash (same as SetUserFTA / PS-SFTA).
    /// </summary>
    public static class UserChoiceHelper
    {
        private static readonly uint[] SeedA = { 0x69FB0000U, 0x79F8A395U, 0x3CE8EC25U, 0x10FA9605U };
        private static readonly uint[] SeedB = { 0x12CEB96DU, 0x2B890000U, 0x5B9F0000U, 0x2C7C6901U };

        private const string FileExtsRoot = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\";
        private const string UserExperience =
            "User Choice set via Windows User Experience {D18B6DD5-6124-4341-9318-804003BAFA0B}";

        /// <summary>
        /// Sets the default ProgId for a file extension for the current user. Returns false if
        /// the key's write time did not settle within three attempts.
        /// </summary>
        public static bool SetDefault(string extension, string progId)
        {
            string ext = (extension ?? string.Empty).ToLowerInvariant();
            string sid = WindowsIdentity.GetCurrent().User.Value;
            string subKey = FileExtsRoot + ext + @"\UserChoice";

            using (RegistryKey hkcu = Registry.CurrentUser)
            {
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    long fileTime = DateTime.UtcNow.ToFileTimeUtc();
                    string ts = TimestampHex(fileTime);
                    string baseInfo = (ext + sid + progId + ts + UserExperience).ToLowerInvariant();
                    string hash = LegacyHash(baseInfo);

                    hkcu.DeleteSubKeyTree(subKey, false);
                    using (RegistryKey key = hkcu.CreateSubKey(subKey))
                    {
                        if (key == null) return false;
                        key.SetValue("Hash", hash, RegistryValueKind.String);
                        key.SetValue("ProgId", progId, RegistryValueKind.String);
                    }

                    long written = GetLastWriteFileTime(subKey);
                    if (written >= 0 && (written - (written % 600000000L)) == (fileTime - (fileTime % 600000000L)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static void NotifyAssociationsChanged()
        {
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        private static string TimestampHex(long fileTime)
        {
            long minute = fileTime - (fileTime % 600000000L);
            return ((minute >> 32) & 0xFFFFFFFFL).ToString("x8") + (minute & 0xFFFFFFFFL).ToString("x8");
        }

        private static string LegacyHash(string baseInfo)
        {
            ushort[] units = new ushort[baseInfo.Length + 1];
            for (int i = 0; i < baseInfo.Length; i++) units[i] = baseInfo[i];
            byte[] bytes = new byte[units.Length * 2];
            for (int i = 0; i < units.Length; i++)
            {
                bytes[2 * i] = (byte)units[i];
                bytes[2 * i + 1] = (byte)(units[i] >> 8);
            }

            int mixCount = MixCount(bytes.Length);
            if (mixCount < 2) return string.Empty;

            uint[] md5 = new uint[4];
            using (var md = MD5.Create())
            {
                byte[] h = md.ComputeHash(bytes);
                for (int i = 0; i < 4; i++) md5[i] = BitConverter.ToUInt32(h, i * 4);
            }

            uint[] dw = new uint[(units.Length + 1) / 2];
            for (int i = 0; i < dw.Length; i++)
            {
                uint lo = units[i * 2];
                uint hi = (i * 2 + 1 < units.Length) ? units[i * 2 + 1] : 0U;
                dw[i] = lo | (hi << 16);
            }

            uint[] pa = new uint[2], pb = new uint[2];
            MixA(dw, mixCount, md5, SeedA, pa);
            MixB(dw, mixCount, md5, SeedB, pb);

            byte[] final8 = new byte[8];
            Array.Copy(BitConverter.GetBytes(pa[0] ^ pb[0]), 0, final8, 0, 4);
            Array.Copy(BitConverter.GetBytes(pa[1] ^ pb[1]), 0, final8, 4, 4);
            return Convert.ToBase64String(final8);
        }

        private static int MixCount(int byteLen)
        {
            int dwordLen = byteLen >> 2;
            return ((byteLen & 4) == 0) ? dwordLen : dwordLen - 1;
        }

        private static void MixA(uint[] p, int count, uint[] md5, uint[] seed, uint[] outPair)
        {
            unchecked
            {
                uint md0 = md5[0] | 1U, md1 = (md5[1] | 1U) + 0x13DB0000U;
                uint sum = 0, acc = 0; int i = 0;
                uint loops = (((uint)count - 2U) >> 1) + 1U;
                uint mul = md0 + seed[0];
                while (loops-- != 0)
                {
                    acc += p[i];
                    uint x = acc, hi = x >> 16; i += 2;
                    uint t = x * mul - hi * seed[3];
                    uint ss = t * seed[1] + (t >> 16) * 0x689B6B9FU;
                    uint part1 = ss * 0xEA970001U - (ss >> 16) * 0x3C101569U;
                    uint w = p[i - 1] + part1;
                    uint t2 = w * md1 - (w >> 16) * seed[2];
                    uint temp = t2 * 0x59C3AF2DU - (t2 >> 16) * 0x2232E0F1U;
                    acc = (temp >> 16) * 0x35BD1EC9U + temp * 0x1EC90001U;
                    sum += part1 + acc;
                }
                outPair[0] = acc; outPair[1] = sum;
            }
        }

        private static void MixB(uint[] p, int count, uint[] md5, uint[] seed, uint[] outPair)
        {
            unchecked
            {
                uint md1 = md5[1] | 1U, md0 = md5[0] | 1U;
                uint sum = 0, acc = 0; int idx = 0;
                uint loops = (((uint)count - 2U) >> 1) + 1U;
                while (loops-- != 0)
                {
                    uint x = p[idx] + acc; idx += 2;
                    uint t = x * md0;
                    uint a = t * 0xB1110000U - (t >> 16) * 0x30674EEFU;
                    uint b = a * seed[2];
                    uint c = b - (a >> 16) * 0x78F7A461U;
                    c = (c >> 16) * seed[0] - (a >> 16) * 0x164D0000U - b * 0x46930000U;
                    uint d = (c >> 16) * 0x257E1D83U + c * 0x1D830000U;
                    uint e = p[idx - 1] + d;
                    uint f = e * md1;
                    uint g = f * 0x16F50000U - (f >> 16) * 0x5D8BE90BU;
                    uint h = (g >> 16) * seed[3];
                    uint ii = g * 0x69010000U + h;
                    uint j = ii * seed[1];
                    uint k = ((0U - h) - g * 0x69010000U) >> 16;
                    uint m = k * 0x7C932B89U - j;
                    uint nn = k * 0xF2310000U - (m >> 16) * 0x405B6097U;
                    nn += j * 0x60970000U;
                    acc = nn; sum += d + acc;
                }
                outPair[0] = acc; outPair[1] = sum;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }

        private static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int RegOpenKeyEx(IntPtr hKey, string subKey, uint options, int sam, out IntPtr result);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern int RegQueryInfoKey(IntPtr hKey, IntPtr lpClass, IntPtr lpcchClass, IntPtr lpReserved,
            IntPtr lpcSubKeys, IntPtr lpcbMaxSubKeyLen, IntPtr lpcbMaxClassLen, IntPtr lpcValues,
            IntPtr lpcbMaxValueNameLen, IntPtr lpcbMaxValueLen, IntPtr lpcbSecurityDescriptor,
            out FILETIME lpftLastWriteTime);

        [DllImport("advapi32.dll")]
        private static extern int RegCloseKey(IntPtr hKey);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private static long GetLastWriteFileTime(string subKey)
        {
            IntPtr h;
            int rc = RegOpenKeyEx(HKEY_CURRENT_USER, subKey, 0, 0x20019, out h);
            if (rc != 0) return -1;
            try
            {
                FILETIME ft;
                rc = RegQueryInfoKey(h, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                    IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out ft);
                if (rc != 0) return -1;
                return ((long)ft.dwHighDateTime << 32) | ft.dwLowDateTime;
            }
            finally
            {
                RegCloseKey(h);
            }
        }
    }
}
