using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NectorPC
{
    /// <summary>Colours, fonts and small custom controls shared by every screen (dark theme matching the terminal).</summary>
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 17, 25);
        public static readonly Color Sidebar = Color.FromArgb(8, 13, 20);
        public static readonly Color Panel = Color.FromArgb(18, 27, 39);
        public static readonly Color Panel2 = Color.FromArgb(27, 39, 54);
        public static readonly Color Input = Color.FromArgb(14, 22, 33);
        public static readonly Color Hover = Color.FromArgb(38, 54, 74);
        public static readonly Color Line = Color.FromArgb(36, 50, 68);
        public static readonly Color Fg = Color.FromArgb(223, 231, 241);
        public static readonly Color Muted = Color.FromArgb(138, 155, 176);
        public static readonly Color Accent = Color.FromArgb(46, 196, 160);
        public static readonly Color AccentHover = Color.FromArgb(72, 214, 180);
        public static readonly Color AccentDown = Color.FromArgb(36, 160, 130);
        public static readonly Color AccentDim = Color.FromArgb(20, 84, 73);
        public static readonly Color OnAccent = Color.FromArgb(7, 16, 29);
        public static readonly Color Danger = Color.FromArgb(240, 100, 106);
        public static readonly Color DangerDim = Color.FromArgb(112, 38, 48);

        public static Font F(float size, FontStyle style) { return new Font("Segoe UI", size, style); }
        public static Font F(float size) { return F(size, FontStyle.Regular); }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
            if (rad < 1) { p.AddRectangle(r); return p; }
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---------- applies the theme to a whole window ----------

        public static void Apply(Control root)
        {
            root.BackColor = Bg;
            root.ForeColor = Fg;
            if (root.Font.FontFamily.Name != "Segoe UI") root.Font = F(10);
            foreach (Control c in root.Controls) Style(c);
        }

        private static void FixFont(Control c)
        {
            Font f = c.Font;
            if (f.FontFamily.Name == "Segoe UI") return;
            float size = (Math.Abs(f.Size - 8.25f) < 0.1f || Math.Abs(f.Size - 9f) < 0.1f) ? 10f : f.Size;
            c.Font = new Font("Segoe UI", size, f.Style);
        }

        private static void Style(Control c)
        {
            if ((c.Tag as string) == "keep") return;
            FixFont(c);

            Button b = c as Button;
            RadioButton rb = c as RadioButton;
            RichTextBox rtb = c as RichTextBox;
            TextBox tb = c as TextBox;
            ListBox lb = c as ListBox;
            ComboBox cb = c as ComboBox;
            LinkLabel link = c as LinkLabel;
            Label lab = c as Label;

            if (b != null) StyleButton(b);
            else if (rb != null)
            {
                if (rb.Appearance == Appearance.Button)
                {
                    rb.FlatStyle = FlatStyle.Flat;
                    rb.BackColor = Panel2;
                    rb.ForeColor = Fg;
                    rb.Cursor = Cursors.Hand;
                    rb.FlatAppearance.BorderColor = Line;
                    rb.FlatAppearance.CheckedBackColor = AccentDim;
                    rb.FlatAppearance.MouseOverBackColor = Hover;
                }
            }
            else if (rtb != null)
            {
                rtb.BackColor = Panel;
                rtb.ForeColor = Fg;
                rtb.BorderStyle = BorderStyle.None;
            }
            else if (tb != null)
            {
                if (tb.ReadOnly && tb.Multiline) { tb.BackColor = Panel; tb.BorderStyle = BorderStyle.None; }
                else { tb.BackColor = Input; tb.BorderStyle = BorderStyle.FixedSingle; }
                tb.ForeColor = Fg;
            }
            else if (lb != null)
            {
                lb.BackColor = Panel;
                lb.ForeColor = Fg;
                lb.BorderStyle = BorderStyle.None;
            }
            else if (cb != null)
            {
                cb.FlatStyle = FlatStyle.Flat;
                cb.BackColor = Input;
                cb.ForeColor = Fg;
            }
            else if (link != null)
            {
                link.LinkColor = Accent;
                link.ActiveLinkColor = AccentHover;
                link.VisitedLinkColor = Accent;
            }
            else if (lab != null)
            {
                if (lab.ForeColor == SystemColors.GrayText) lab.ForeColor = Muted;
                else if (lab.ForeColor == Color.Firebrick) lab.ForeColor = Danger;
            }

            foreach (Control child in c.Controls) Style(child);
        }

        public static void StyleButton(Button b)
        {
            string t = b.Tag as string;
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            if (t == "option")
            {
                b.ForeColor = Fg;
                b.FlatAppearance.BorderColor = Line;
            }
            else if (t == "accent")
            {
                b.BackColor = Accent;
                b.ForeColor = OnAccent;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = AccentHover;
                b.FlatAppearance.MouseDownBackColor = AccentDown;
            }
            else if (t == "danger")
            {
                b.BackColor = Panel;
                b.ForeColor = Danger;
                b.FlatAppearance.BorderColor = DangerDim;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 28, 34);
            }
            else
            {
                b.BackColor = Panel2;
                b.ForeColor = Fg;
                b.FlatAppearance.BorderColor = Line;
                b.FlatAppearance.MouseOverBackColor = Hover;
            }
        }

        // ---------- text field with a rounded border ----------

        public static Panel Field(TextBox tb, int width, Control right)
        {
            FieldPanel p = new FieldPanel();
            p.Width = width;
            tb.Tag = "keep";
            tb.BorderStyle = BorderStyle.None;
            tb.BackColor = Input;
            tb.ForeColor = Fg;
            tb.Font = F(11);
            tb.Dock = DockStyle.Fill;
            p.Controls.Add(tb);
            if (right != null)
            {
                right.Dock = DockStyle.Right;
                p.Controls.Add(right);
            }
            tb.Enter += delegate { p.Active = true; p.Invalidate(); };
            tb.Leave += delegate { p.Active = false; p.Invalidate(); };
            return p;
        }

        // ---------- owner-drawn list rows (lessons) ----------

        public static void DrawListItem(object sender, DrawItemEventArgs e)
        {
            ListBox lb = (ListBox)sender;
            if (e.Index < 0) return;
            Graphics g = e.Graphics;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush bg = new SolidBrush(sel ? Panel2 : Panel)) g.FillRectangle(bg, e.Bounds);

            string text = lb.Items[e.Index].ToString();
            bool done = text.StartsWith("\u2713");
            string label = text.TrimStart(' ', '\u2713');

            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (sel)
                using (SolidBrush bar = new SolidBrush(Accent))
                    g.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 4, 3, e.Bounds.Height - 8);

            Rectangle c = new Rectangle(e.Bounds.X + 14, e.Bounds.Y + (e.Bounds.Height - 16) / 2, 16, 16);
            if (done)
            {
                using (SolidBrush ab = new SolidBrush(Accent)) g.FillEllipse(ab, c);
                using (Pen tick = new Pen(OnAccent, 2f))
                    g.DrawLines(tick, new Point[] { new Point(c.X + 4, c.Y + 8), new Point(c.X + 7, c.Y + 11), new Point(c.X + 12, c.Y + 5) });
            }
            else
            {
                using (Pen ring = new Pen(Hover, 1.5f)) g.DrawEllipse(ring, c.X, c.Y, c.Width - 1, c.Height - 1);
            }

            Rectangle tr = new Rectangle(e.Bounds.X + 40, e.Bounds.Y, e.Bounds.Width - 48, e.Bounds.Height);
            TextRenderer.DrawText(g, label, lb.Font, tr, sel ? Fg : (done ? Muted : Fg),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------- custom controls ----------

    public class FieldPanel : Panel
    {
        public bool Active;

        public FieldPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Input;
            Height = 42;
            Padding = new Padding(12, 10, 10, 6);
            Tag = "keep";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.Round(r, 7))
            using (SolidBrush b = new SolidBrush(Theme.Input))
            using (Pen pen = new Pen(Active ? Theme.Accent : Theme.Line, 1f))
            {
                g.FillPath(b, gp);
                g.DrawPath(pen, gp);
            }
        }
    }

    public class Card : Panel
    {
        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
            Padding = new Padding(16);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.Round(r, 10))
            using (SolidBrush b = new SolidBrush(Theme.Panel))
            using (Pen pen = new Pen(Theme.Line, 1f))
            {
                g.FillPath(b, gp);
                g.DrawPath(pen, gp);
            }
        }
    }

    /// <summary>A group box drawn as a dark rounded card with a small title.</summary>
    public class CardBox : GroupBox
    {
        public CardBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.Round(r, 10))
            using (SolidBrush b = new SolidBrush(Theme.Panel))
            using (Pen pen = new Pen(Theme.Line, 1f))
            {
                g.FillPath(b, gp);
                g.DrawPath(pen, gp);
            }
            using (Font f = Theme.F(8.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, Text.ToUpper(), f, new Point(14, 8), Theme.Muted);
        }
    }

    public class ProgressStrip : Control
    {
        private double val;

        public ProgressStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 8;
            Tag = "keep";
        }

        public double Value
        {
            get { return val; }
            set { val = Math.Max(0, Math.Min(1, value)); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.Round(track, 4))
            using (SolidBrush b = new SolidBrush(Theme.Line)) g.FillPath(b, gp);
            int fw = (int)Math.Round((Width - 1) * val);
            if (fw >= 3)
            {
                using (GraphicsPath fp = Theme.Round(new Rectangle(0, 0, fw, Height - 1), 4))
                using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, fp);
            }
        }
    }

    public class NavItem : Control
    {
        private bool active, hover;

        public NavItem(string text)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = text;
            Size = new Size(220, 46);
            Cursor = Cursors.Hand;
            Tag = "keep";
        }

        public bool Active
        {
            get { return active; }
            set { active = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Sidebar);
            Rectangle r = new Rectangle(10, 3, Width - 21, Height - 7);
            if (active || hover)
            {
                using (GraphicsPath gp = Theme.Round(r, 8))
                using (SolidBrush b = new SolidBrush(active ? Theme.Panel2 : Theme.Panel)) g.FillPath(b, gp);
            }
            if (active)
                using (SolidBrush bar = new SolidBrush(Theme.Accent))
                    g.FillRectangle(bar, 10, r.Y + 9, 3, r.Height - 18);
            using (Font f = Theme.F(10.5f, active ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Text, f, new Rectangle(28, r.Y, r.Width - 24, r.Height),
                    active ? Theme.Fg : Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class Avatar : Control
    {
        private readonly string initial;

        public Avatar(string name, int size)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(size, size);
            Tag = "keep";
            initial = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpper();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (SolidBrush b = new SolidBrush(Theme.AccentDim)) g.FillEllipse(b, r);
            using (Pen p = new Pen(Theme.Accent, 1.5f)) g.DrawEllipse(p, r);
            using (Font f = Theme.F(Width * 0.34f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            using (SolidBrush tb = new SolidBrush(Theme.Fg))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(initial, f, tb, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }
}
