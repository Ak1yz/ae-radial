using System;
using System.IO;
using System.Text;

namespace AeRadial
{
    class WheelItem
    {
        public string Label;    // 显示名
        public string Hint;     // 快捷键提示
        public int[] Keys;      // 虚拟键序列，最后一个是主键；null 表示走脚本
        public string Script;   // 脚本 id

        public WheelItem(string label, string hint, int[] keys, string script)
        {
            Label = label;
            Hint = hint;
            Keys = keys;
            Script = script;
        }
    }

    static class WheelData
    {
        public const int VK_SHIFT = 0x10;
        public const int VK_CONTROL = 0x11;
        public const int VK_MENU = 0x12;

        // 所有可选动作，设置界面从这里挑
        public static readonly WheelItem[] Catalog = new WheelItem[]
        {
            // 工具栏
            new WheelItem("选择", "V", new int[] { 0x56 }, null),
            new WheelItem("文字", "Ctrl+T", new int[] { VK_CONTROL, 0x54 }, null),
            new WheelItem("形状", "Q", new int[] { 0x51 }, null),
            new WheelItem("钢笔", "G", new int[] { 0x47 }, null),
            new WheelItem("锚点", "Y", new int[] { 0x59 }, null),
            new WheelItem("旋转", "W", new int[] { 0x57 }, null),
            new WheelItem("手形", "H", new int[] { 0x48 }, null),
            new WheelItem("缩放", "Z", new int[] { 0x5A }, null),
            // 新建图层 / 合成
            new WheelItem("纯色层", "Ctrl+Y", new int[] { VK_CONTROL, 0x59 }, null),
            new WheelItem("文字层", "Ctrl+A+S+T", new int[] { VK_CONTROL, VK_MENU, VK_SHIFT, 0x54 }, null),
            new WheelItem("形状层", "脚本", null, "newShapeLayer"),
            new WheelItem("调整层", "Ctrl+Alt+Y", new int[] { VK_CONTROL, VK_MENU, 0x59 }, null),
            new WheelItem("空对象", "Ctrl+A+S+Y", new int[] { VK_CONTROL, VK_MENU, VK_SHIFT, 0x59 }, null),
            new WheelItem("摄像机", "Ctrl+A+S+C", new int[] { VK_CONTROL, VK_MENU, VK_SHIFT, 0x43 }, null),
            new WheelItem("灯光", "Ctrl+A+S+L", new int[] { VK_CONTROL, VK_MENU, VK_SHIFT, 0x4C }, null),
            new WheelItem("新建合成", "Ctrl+N", new int[] { VK_CONTROL, 0x4E }, null)
        };

        // 每个位置放 Catalog 的下标，-1 = 空
        public static int[] OuterSlots = new int[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        public static int[] InnerSlots = new int[] { 8, 9, 10, 11, 12, 13, 14, 15 };

        // 轮盘大小，百分比
        public static int ScalePercent = 100;

        // 唤出键（Win32 虚拟键码），默认 Caps Lock（Tab 在 AE 里有冲突）
        public static int TriggerVk = 0x14;

        // 设置里可选的唤出键
        public static readonly int[] TriggerKeys = new int[] { 0x14, 0x09, 0xC0, 0x70 };
        public static readonly string[] TriggerNames = new string[] { "Caps Lock", "Tab", "~ / `", "F1" };

        public static string TriggerName
        {
            get
            {
                for (int i = 0; i < TriggerKeys.Length; i++)
                {
                    if (TriggerKeys[i] == TriggerVk) return TriggerNames[i];
                }
                return "Caps Lock";
            }
        }

        public static string FilePath
        {
            get
            {
                return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AeRadial"), "settings.ini");
            }
        }

        public static WheelItem Slot(bool outer, int i)
        {
            int k = (outer ? OuterSlots : InnerSlots)[i];
            return (k >= 0 && k < Catalog.Length) ? Catalog[k] : null;
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (key == "scale")
                    {
                        int p;
                        if (int.TryParse(val, out p)) ScalePercent = Clamp(p, 70, 140);
                    }
                    else if (key == "outer")
                    {
                        ParseSlots(val, OuterSlots);
                    }
                    else if (key == "inner")
                    {
                        ParseSlots(val, InnerSlots);
                    }
                    else if (key == "trigger")
                    {
                        int v;
                        if (int.TryParse(val, out v)) SetTrigger(v);
                    }
                }
            }
            catch
            {
            }
        }

        public static void SetTrigger(int vk)
        {
            for (int i = 0; i < TriggerKeys.Length; i++)
            {
                if (TriggerKeys[i] == vk) { TriggerVk = vk; return; }
            }
        }
        static void ParseSlots(string val, int[] slots)
        {
            string[] parts = val.Split(',');
            for (int i = 0; i < slots.Length && i < parts.Length; i++)
            {
                int k;
                if (!int.TryParse(parts[i].Trim(), out k)) continue;
                if (k < -1 || k >= Catalog.Length) continue;
                slots[i] = k;
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("scale=" + ScalePercent);
                sb.AppendLine("trigger=" + TriggerVk);
                sb.AppendLine("outer=" + Join(OuterSlots));
                sb.AppendLine("inner=" + Join(InnerSlots));
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        static string Join(int[] a)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < a.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(a[i]);
            }
            return sb.ToString();
        }

        static int Clamp(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
