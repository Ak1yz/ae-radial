using System;
using System.Drawing;
using System.Windows.Forms;

namespace AeRadial
{
    // 设置界面：每个位置放什么 + 轮盘大小，改完立即生效并保存
    class SettingsForm : Form
    {
        static readonly Color Bg = Color.FromArgb(15, 17, 27);
        static readonly Color RowBg = Color.FromArgb(25, 30, 50);
        static readonly Color Accent = Color.FromArgb(30, 52, 186);
        static readonly Color Edge = Color.FromArgb(56, 72, 140);
        static readonly Color TextCol = Color.FromArgb(238, 241, 255);
        static readonly Color Dim = Color.FromArgb(128, 140, 186);

        static readonly string[] Pos = { "顶部", "右上", "右", "右下", "底部", "左下", "左", "左上" };

        readonly TrackBar scaleBar;
        readonly Label scaleVal;
        bool loading = true;

        public SettingsForm()
        {
            Text = "AE 轮盘 · 设置";
            Font = new Font("Microsoft YaHei UI", 9f);
            BackColor = Bg;
            ForeColor = TextCol;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(660, 472);
            TopMost = true;

            Label sizeLabel = new Label();
            sizeLabel.Text = "轮盘大小";
            sizeLabel.AutoSize = true;
            sizeLabel.ForeColor = TextCol;
            sizeLabel.Location = new Point(22, 27);
            Controls.Add(sizeLabel);

            scaleBar = new TrackBar();
            scaleBar.Minimum = 70;
            scaleBar.Maximum = 140;
            scaleBar.TickFrequency = 10;
            scaleBar.SmallChange = 5;
            scaleBar.LargeChange = 10;
            scaleBar.Value = WheelData.ScalePercent;
            scaleBar.Location = new Point(96, 18);
            scaleBar.Size = new Size(420, 34);
            scaleBar.BackColor = Bg;
            scaleBar.ValueChanged += OnScaleChanged;
            Controls.Add(scaleBar);

            scaleVal = new Label();
            scaleVal.Text = WheelData.ScalePercent + "%";
            scaleVal.AutoSize = true;
            scaleVal.ForeColor = TextCol;
            scaleVal.Location = new Point(526, 27);
            Controls.Add(scaleVal);

            Label keyLabel = new Label();
            keyLabel.Text = "唤出按键";
            keyLabel.AutoSize = true;
            keyLabel.ForeColor = TextCol;
            keyLabel.Location = new Point(22, 67);
            Controls.Add(keyLabel);

            SlotCombo keyCombo = new SlotCombo();
            keyCombo.Location = new Point(96, 59);
            keyCombo.Width = 130;
            for (int i = 0; i < WheelData.TriggerNames.Length; i++) keyCombo.Items.Add(WheelData.TriggerNames[i]);
            keyCombo.SelectedIndex = Array.IndexOf(WheelData.TriggerKeys, WheelData.TriggerVk);
            keyCombo.SelectedIndexChanged += delegate
            {
                if (loading) return;
                int idx = keyCombo.SelectedIndex;
                if (idx < 0) return;
                WheelData.SetTrigger(WheelData.TriggerKeys[idx]);
                WheelData.Save();
            };
            Controls.Add(keyCombo);

            Label keyHint = new Label();
            keyHint.Text = "按住它呼出轮盘，松开执行（只在 AE 窗口里生效）";
            keyHint.AutoSize = true;
            keyHint.ForeColor = Dim;
            keyHint.Location = new Point(240, 67);
            Controls.Add(keyHint);

            Controls.Add(Header("外环（外圈 8 格）", 22, 100));
            Controls.Add(Header("内环（内圈 8 格）", 346, 100));

            for (int i = 0; i < 8; i++)
            {
                AddRow(true, i, 24, 70, 128 + i * 36);
                AddRow(false, i, 348, 394, 128 + i * 36);
            }

            Label tip = new Label();
            tip.Text = "修改立即生效并自动保存";
            tip.AutoSize = true;
            tip.ForeColor = Dim;
            tip.Location = new Point(22, 430);
            Controls.Add(tip);

            Button done = new Button();
            done.Text = "完成";
            done.FlatStyle = FlatStyle.Flat;
            done.FlatAppearance.BorderColor = Edge;
            done.BackColor = Accent;
            done.ForeColor = Color.White;
            done.Location = new Point(556, 416);
            done.Size = new Size(82, 30);
            done.DialogResult = DialogResult.OK;
            Controls.Add(done);
            AcceptButton = done;

            loading = false;
        }

        static Label Header(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Dim;
            l.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            l.Location = new Point(x, y);
            return l;
        }

        void AddRow(bool outer, int i, int labelX, int comboX, int y)
        {
            Label l = new Label();
            l.Text = Pos[i];
            l.AutoSize = true;
            l.ForeColor = TextCol;
            l.Location = new Point(labelX, y + 4);
            Controls.Add(l);

            SlotCombo c = new SlotCombo();
            c.Location = new Point(comboX, y);
            c.Width = 250;
            c.Items.Add("空");
            for (int k = 0; k < WheelData.Catalog.Length; k++)
            {
                WheelItem it = WheelData.Catalog[k];
                c.Items.Add(it.Hint == "脚本" ? it.Label : it.Label + "    " + it.Hint);
            }
            int cur = (outer ? WheelData.OuterSlots : WheelData.InnerSlots)[i];
            c.SelectedIndex = cur + 1;
            c.SelectedIndexChanged += delegate
            {
                if (loading) return;
                int k = c.SelectedIndex - 1;
                if (outer) WheelData.OuterSlots[i] = k;
                else WheelData.InnerSlots[i] = k;
                WheelData.Save();
            };
            Controls.Add(c);
        }

        void OnScaleChanged(object sender, EventArgs e)
        {
            if (loading) return;
            WheelData.ScalePercent = scaleBar.Value;
            scaleVal.Text = scaleBar.Value + "%";
            WheelData.Save();
        }

        class SlotCombo : ComboBox
        {
            static readonly StringFormat Fmt = CreateFmt();

            static StringFormat CreateFmt()
            {
                StringFormat f = new StringFormat();
                f.LineAlignment = StringAlignment.Center;
                f.FormatFlags = StringFormatFlags.NoWrap;
                f.Trimming = StringTrimming.EllipsisCharacter;
                return f;
            }

            public SlotCombo()
            {
                DropDownStyle = ComboBoxStyle.DropDownList;
                FlatStyle = FlatStyle.Flat;
                DrawMode = DrawMode.OwnerDrawFixed;
                ItemHeight = 22;
                BackColor = RowBg;
                ForeColor = TextCol;
            }

            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush b = new SolidBrush(sel ? Accent : RowBg))
                    e.Graphics.FillRectangle(b, e.Bounds);
                using (SolidBrush t = new SolidBrush(sel ? Color.White : TextCol))
                    e.Graphics.DrawString(GetItemText(Items[e.Index]), Font, t, new RectangleF(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), Fmt);
            }
        }
    }
}
