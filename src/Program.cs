using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AeRadial
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "--shot")
                {
                    WheelForm.SavePreview(args[i + 1]);
                    return;
                }
            }
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--demo")
                {
                    RunDemo();
                    return;
                }
                if (args[i] == "--settings")
                {
                    WheelData.Load();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new SettingsForm());
                    return;
                }
            }

            bool created;
            using (Mutex single = new Mutex(true, "AeRadial.SingleInstance", out created))
            {
                if (!created)
                {
                    WheelData.Load();
                    MessageBox.Show("AE 轮盘已经在运行了。" + Environment.NewLine + Environment.NewLine + "图标在任务栏右下角的托盘区（折叠在 ^ 里）。" + Environment.NewLine + "打开 After Effects，在 AE 窗口里按住 " + WheelData.TriggerName + " 呼出轮盘，松手执行。", "AE 轮盘", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                WheelData.Load();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());
            }
        }

        // 不打开 AE 也能看轮盘长什么样：在当前鼠标位置显示 3.5 秒，松手不执行动作
        static void RunDemo()
        {
            WheelData.Load();
            Application.EnableVisualStyles();
            WheelForm w = new WheelForm();
            w.Demo = true;
            w.OpenAtCursor();
            DateTime end = DateTime.Now.AddSeconds(3.5);
            while (DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
            w.Close();
            w.Dispose();
        }
    }

    class TrayContext : ApplicationContext
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "AeRadial";

        readonly NotifyIcon tray;
        readonly WheelForm wheel;
        readonly KeyboardHook hook;
        readonly ToolStripMenuItem autoStartItem;
        readonly ToolStripMenuItem titleItem;

        public TrayContext()
        {
            wheel = new WheelForm();
            wheel.RequestSettings = ShowSettings;

            hook = new KeyboardHook();
            hook.OnTriggerDown = HandleTriggerDown;
            hook.OnTriggerUp = HandleTriggerUp;
            hook.OnEscDown = HandleEsc;

            autoStartItem = new ToolStripMenuItem("开机自启");
            autoStartItem.Checked = IsAutoStartEnabled();
            autoStartItem.Click += ToggleAutoStart;

            titleItem = new ToolStripMenuItem("AE 轮盘 · " + TriggerPhrase());
            titleItem.Enabled = false;

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(titleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("设置…", null, new EventHandler(OnSettingsMenu)));
            menu.Items.Add(autoStartItem);
            menu.Items.Add(new ToolStripMenuItem("退出", null, new EventHandler(OnExit)));

            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Application;
            tray.Text = "AE 轮盘：" + TriggerPhrase();
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            new ToastForm("AE 轮盘 · 启动成功", "在 AE 里按住 " + WheelData.TriggerName + " 呼出轮盘，松手执行").Show();
        }

        void ShowSettings()
        {
            using (SettingsForm f = new SettingsForm())
            {
                f.ShowDialog();
            }
            titleItem.Text = "AE 轮盘 · " + TriggerPhrase();
            tray.Text = "AE 轮盘：" + TriggerPhrase();
        }

        static string TriggerPhrase()
        {
            return "按住 " + WheelData.TriggerName + " 呼出";
        }

        void OnSettingsMenu(object sender, EventArgs e)
        {
            ShowSettings();
        }

        bool HandleTriggerDown()
        {
            if (wheel.Visible) return true; // 按住产生的重复 keydown，直接吞掉
            if (!AeWindow.IsForeground()) return false; // 不在 AE 里就不拦 Tab
            wheel.OpenAtCursor();
            return true;
        }

        bool HandleTriggerUp()
        {
            if (!wheel.Visible) return false;
            wheel.Commit();
            return true;
        }

        bool HandleEsc()
        {
            if (!wheel.Visible) return false;
            wheel.Cancel();
            return true;
        }

        void OnExit(object sender, EventArgs e)
        {
            ExitThread();
        }

        static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return k != null && k.GetValue(RunName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        void ToggleAutoStart(object sender, EventArgs e)
        {
            bool enable = !autoStartItem.Checked;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (enable) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(RunName, false);
                }
                autoStartItem.Checked = enable;
            }
            catch (Exception ex)
            {
                tray.ShowBalloonTip(2000, "AE 轮盘", "设置开机自启失败：" + ex.Message, ToolTipIcon.Warning);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (hook != null) hook.Dispose();
                if (wheel != null) wheel.Dispose();
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
