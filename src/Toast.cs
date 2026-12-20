using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AeRadial
{
    // 启动成功后自己画的提示条：不抢焦点、不依赖系统通知设置
    class ToastForm : Form
    {
        static readonly Color Bg = Color.FromArgb(15, 17, 27);
        static readonly Color Accent = Color.FromArgb(30, 52, 186);
        static readonly Color Edge = Color.FromArgb(118, 148, 255);
        static readonly Color TextCol = Color.FromArgb(238, 241, 255);
        static readonly Color Dim = Color.FromArgb(150, 162, 210);

        readonly Timer timer = new Timer();
        readonly string title;
        readonly string body;

        public ToastForm(string title, string body)
        {
            this.title = title;
            this.body = body;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(400, 78);
            BackColor = Bg;
            DoubleBuffered = true;
            timer.Interval = 3600;
            timer.Tick += delegate { timer.Stop(); Close(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);
            using (GraphicsPath path = Rounded(0, 0, Width, Height, 12))
                Region = new Region(path);
            timer.Start();
        }

        static GraphicsPath Rounded(int x, int y, int w, int h, int r)
        {
            int d = r * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d - 1, y, d, d, 270, 90);
            p.AddArc(x + w - d - 1, y + h - d - 1, d, d, 0, 90);
            p.AddArc(x, y + h - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Bg);
            using (GraphicsPath path = Rounded(0, 0, Width - 1, Height - 1, 12))
            using (Pen pen = new Pen(Edge, 1.4f))
                g.DrawPath(pen, path);
            using (GraphicsPath bar = Rounded(14, 18, 5, Height - 36, 2))
            using (SolidBrush b = new SolidBrush(Accent))
                g.FillPath(b, bar);
            using (Font f1 = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold))
            using (Font f2 = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
            using (SolidBrush b1 = new SolidBrush(TextCol))
            using (SolidBrush b2 = new SolidBrush(Dim))
            {
                g.DrawString(title, f1, b1, 30f, 15f);
                g.DrawString(body, f2, b2, 31f, 44f);
            }
        }
    }
}
