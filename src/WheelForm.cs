using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AeRadial
{
    enum RingKind { None = 0, Center = 1, Inner = 2, Outer = 3 }

    class WheelForm : Form
    {
        public const int R_CENTER = 46;
        public const int R_INNER_IN = 52;
        public const int R_INNER_OUT = 108;
        public const int R_OUTER_IN = 114;
        public const int R_OUTER_OUT = 182;
        public const int HALF = R_OUTER_OUT + 12;

        static readonly Color ColOuterFill = Color.FromArgb(15, 17, 27);
        static readonly Color ColInnerFill = Color.FromArgb(25, 30, 50);
        static readonly Color ColCenterFill = Color.FromArgb(7, 8, 13);
        static readonly Color ColAccent = Color.FromArgb(30, 52, 186);
        static readonly Color ColAccentEdge = Color.FromArgb(118, 148, 255);
        static readonly Color ColAccentCenter = Color.FromArgb(26, 38, 88);
        static readonly Color ColText = Color.FromArgb(238, 241, 255);
        static readonly Color ColTextDim = Color.FromArgb(128, 140, 186);
        static readonly Color ColTextOnAccent = Color.White;
        static readonly Color ColLine = Color.FromArgb(38, 50, 100);

        static readonly Font FontLabelIn = new Font("Microsoft YaHei UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FontHintIn = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FontLabelOut = new Font("Microsoft YaHei UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FontHintOut = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font FontCenter = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Regular, GraphicsUnit.Pixel);

        Point anchor;
        Point cursorPos;
        RingKind hiRing = RingKind.None;
        int hiIndex = -1;
        Bitmap frame;
        readonly Timer timer;

        // 松手落在中心时调用（打开设置）
        public Action RequestSettings;
        // 预览模式：不校验 AE 是否在前台，也不执行动作
        public bool Demo;

        public WheelForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = ColCenterFill;

            timer = new Timer();
            timer.Interval = 25;
            timer.Tick += OnTick;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        // 分层窗口的内容全部来自 Render()，不要 GDI 擦背景
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        static double WheelScale
        {
            get { return WheelData.ScalePercent / 100.0; }
        }

        public void OpenAtCursor()
        {
            anchor = Cursor.Position;
            cursorPos = anchor;
            hiRing = RingKind.Center;
            hiIndex = -1;
            if (!Visible) Show();
            // 重新断言最上层：TopMost 属性在 Show 之前设置不一定生效
            TopMost = false;
            TopMost = true;
            Render();
            timer.Start();
        }
        public void Commit()
        {
            if (!Visible) return;
            cursorPos = Cursor.Position;
            UpdateSelection();
            RingKind ring = hiRing;
            int idx = hiIndex;
            timer.Stop();
            Hide();

            if (Demo) return;

            if (ring == RingKind.Center)
            {
                // 不能直接在键盘钩子回调里开模态窗口，丢到消息队列里再开
                if (RequestSettings != null) BeginInvoke(RequestSettings);
            }
            else if (ring == RingKind.Outer && idx >= 0 && idx < 8)
            {
                ActionRunner.Run(WheelData.Slot(true, idx));
            }
            else if (ring == RingKind.Inner && idx >= 0 && idx < 8)
            {
                ActionRunner.Run(WheelData.Slot(false, idx));
            }
        }

        public void Cancel()
        {
            if (!Visible) return;
            timer.Stop();
            Hide();
        }

        void OnTick(object sender, EventArgs e)
        {
            if (!Visible) return;
            if (!Demo && !AeWindow.IsForeground())
            {
                Cancel();
                return;
            }
            cursorPos = Cursor.Position;
            UpdateSelection();
        }

        void UpdateSelection()
        {
            double dx = cursorPos.X - anchor.X;
            double dy = cursorPos.Y - anchor.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double s = WheelScale;

            RingKind ring;
            int idx;
            if (dist < (R_CENTER + 6) * s)
            {
                ring = RingKind.Center;
                idx = -1;
            }
            else
            {
                ring = dist < (R_INNER_OUT + R_OUTER_IN) / 2.0 * s ? RingKind.Inner : RingKind.Outer;
                double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI; // 0 = 右
                double rel = ang + 90.0;                          // 0 = 上
                while (rel < 0) rel += 360.0;
                rel = rel % 360.0;
                idx = (int)Math.Floor((rel + 22.5) / 45.0) % 8;
            }

            if (ring != hiRing || idx != hiIndex)
            {
                hiRing = ring;
                hiIndex = idx;
                Render();
            }
        }

        void Render()
        {
            double s = WheelScale;
            int half = (int)Math.Ceiling(HALF * s);
            int size = half * 2;
            if (frame == null || frame.Width != size)
            {
                if (frame != null) frame.Dispose();
                frame = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            }
            using (Graphics g = Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                if (s != 1.0) g.ScaleTransform((float)s, (float)s);
                float c = size / (2f * (float)s);
                DrawWheel(g, new PointF(c, c), hiRing, hiIndex);
            }
            if (IsHandleCreated) Native.PresentLayered(Handle, frame, anchor.X - half, anchor.Y - half);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && frame != null)
            {
                frame.Dispose();
                frame = null;
            }
            base.Dispose(disposing);
        }

        // ---------- drawing ----------

        static PointF Pt(PointF c, double r, double a)
        {
            return new PointF(c.X + (float)(Math.Cos(a) * r), c.Y + (float)(Math.Sin(a) * r));
        }

        static GraphicsPath CirclePath(PointF c, double r)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddEllipse(c.X - (float)r, c.Y - (float)r, (float)(r * 2), (float)(r * 2));
            return p;
        }

        static void FillAnnulus(Graphics g, PointF c, int rIn, int rOut, Color col)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(c.X - rOut, c.Y - rOut, rOut * 2, rOut * 2);
                p.AddEllipse(c.X - rIn, c.Y - rIn, rIn * 2, rIn * 2);
                p.FillMode = FillMode.Alternate;
                using (SolidBrush b = new SolidBrush(col)) g.FillPath(b, p);
            }
        }

        static void FillSector(Graphics g, PointF c, int rIn, int rOut, int idx, Color col)
        {
            float start = -90f + 45f * idx - 22.5f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddArc(c.X - rOut, c.Y - rOut, rOut * 2, rOut * 2, start, 45f);
                p.AddArc(c.X - rIn, c.Y - rIn, rIn * 2, rIn * 2, start + 45f, -45f);
                p.CloseFigure();
                using (SolidBrush b = new SolidBrush(col)) g.FillPath(b, p);
            }
        }

        static void StrokeSector(Graphics g, PointF c, int rIn, int rOut, int idx, Color col, float width)
        {
            float start = -90f + 45f * idx - 22.5f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddArc(c.X - rOut, c.Y - rOut, rOut * 2, rOut * 2, start, 45f);
                p.AddArc(c.X - rIn, c.Y - rIn, rIn * 2, rIn * 2, start + 45f, -45f);
                p.CloseFigure();
                using (Pen pen = new Pen(col, width)) g.DrawPath(pen, p);
            }
        }

        public static void DrawWheel(Graphics g, PointF c, RingKind hiRing, int hiIndex)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            FillAnnulus(g, c, R_OUTER_IN, R_OUTER_OUT, ColOuterFill);
            FillAnnulus(g, c, R_INNER_IN, R_INNER_OUT, ColInnerFill);
            using (GraphicsPath cp = CirclePath(c, R_CENTER))
            using (SolidBrush b = new SolidBrush(ColCenterFill)) g.FillPath(b, cp);

            using (Pen line = new Pen(ColLine, 1f))
            {
                using (GraphicsPath p = CirclePath(c, R_CENTER)) g.DrawPath(line, p);
                using (GraphicsPath p = CirclePath(c, R_INNER_IN)) g.DrawPath(line, p);
                using (GraphicsPath p = CirclePath(c, R_INNER_OUT)) g.DrawPath(line, p);
                using (GraphicsPath p = CirclePath(c, R_OUTER_IN)) g.DrawPath(line, p);
                using (GraphicsPath p = CirclePath(c, R_OUTER_OUT)) g.DrawPath(line, p);
                for (int i = 0; i < 8; i++)
                {
                    double a = (-90.0 + 45.0 * i - 22.5) * Math.PI / 180.0;
                    g.DrawLine(line, Pt(c, R_INNER_IN, a), Pt(c, R_INNER_OUT, a));
                    g.DrawLine(line, Pt(c, R_OUTER_IN, a), Pt(c, R_OUTER_OUT, a));
                }
            }

            if (hiRing == RingKind.Outer && hiIndex >= 0)
            {
                FillSector(g, c, R_OUTER_IN, R_OUTER_OUT, hiIndex, ColAccent);
                StrokeSector(g, c, R_OUTER_IN, R_OUTER_OUT, hiIndex, ColAccentEdge, 1.4f);
            }
            else if (hiRing == RingKind.Inner && hiIndex >= 0)
            {
                FillSector(g, c, R_INNER_IN, R_INNER_OUT, hiIndex, ColAccent);
                StrokeSector(g, c, R_INNER_IN, R_INNER_OUT, hiIndex, ColAccentEdge, 1.4f);
            }
            else if (hiRing == RingKind.Center)
            {
                using (GraphicsPath cp = CirclePath(c, R_CENTER))
                using (SolidBrush b = new SolidBrush(ColAccentCenter)) g.FillPath(b, cp);
                using (GraphicsPath cp = CirclePath(c, R_CENTER))
                using (Pen pen = new Pen(ColAccentEdge, 1.4f)) g.DrawPath(pen, cp);
            }

            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            for (int i = 0; i < 8; i++)
            {
                double a = (-90.0 + 45.0 * i) * Math.PI / 180.0;

                WheelItem inner = WheelData.Slot(false, i);
                if (inner != null)
                {
                    bool selIn = hiRing == RingKind.Inner && hiIndex == i;
                    using (SolidBrush bName = new SolidBrush(selIn ? ColTextOnAccent : ColText))
                    using (SolidBrush bHint = new SolidBrush(selIn ? Color.FromArgb(226, 234, 255) : ColTextDim))
                    {
                        g.DrawString(inner.Label, FontLabelIn, bName, Pt(c, 86, a), sf);
                        g.DrawString(inner.Hint, FontHintIn, bHint, Pt(c, 71, a), sf);
                    }
                }

                WheelItem outer = WheelData.Slot(true, i);
                if (outer != null)
                {
                    bool selOut = hiRing == RingKind.Outer && hiIndex == i;
                    using (SolidBrush bName = new SolidBrush(selOut ? ColTextOnAccent : ColText))
                    using (SolidBrush bHint = new SolidBrush(selOut ? Color.FromArgb(226, 234, 255) : ColTextDim))
                    {
                        g.DrawString(outer.Label, FontLabelOut, bName, Pt(c, 154, a), sf);
                        g.DrawString(outer.Hint, FontHintOut, bHint, Pt(c, 136, a), sf);
                    }
                }
            }

            using (SolidBrush b = new SolidBrush(hiRing == RingKind.Center ? Color.White : ColText))
            {
                g.DrawString("设置", FontCenter, b, c, sf);
            }
        }

        public static void SavePreview(string path)
        {
            int w = HALF * 2;
            using (Bitmap bmp = new Bitmap(w * 2 + 30, w + 20))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(16, 16, 20));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                DrawWheel(g, new PointF(w / 2f + 10, w / 2f + 10), RingKind.Outer, 2);
                DrawWheel(g, new PointF(w + w / 2f + 20, w / 2f + 10), RingKind.Inner, 1);
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
