using System;
using System.Diagnostics;
using System.Collections.Generic;

namespace AeRadial
{
    static class AeWindow
    {
        static readonly Dictionary<int, bool> cache = new Dictionary<int, bool>();

        public static bool IsForeground()
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            bool isAe;
            if (cache.TryGetValue((int)pid, out isAe)) return isAe;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    isAe = string.Equals(p.ProcessName, "AfterFX", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                isAe = false;
            }
            cache[(int)pid] = isAe;
            return isAe;
        }

        public static string FindExecutable()
        {
            try
            {
                Process[] list = Process.GetProcessesByName("AfterFX");
                for (int i = 0; i < list.Length; i++)
                {
                    try
                    {
                        string file = list[i].MainModule.FileName;
                        if (!string.IsNullOrEmpty(file)) return file;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return null;
        }
    }
}
