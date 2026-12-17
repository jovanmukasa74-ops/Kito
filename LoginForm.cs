using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Text;
using System.Windows.Forms;

namespace NectorPC
{
    public class LoginForm : Form
    {
        public Account Result;
        private bool creating;

        private readonly TextBox name = new TextBox();
        private readonly TextBox email = new TextBox();
        private readonly TextBox pass = new TextBox();
        private readonly TextBox confirm = new TextBox();
        private readonly Label nameL = new Label();
        private readonly Label emailL = new Label();
        private readonly Label passL = new Label();
        private readonly Label confirmL = new Label();
        private readonly Panel nameF, emailF, passF, confirmF;
        private readonly Label heading = new Label();
        private readonly Label sub = new Label();
        private readonly Label error = new Label();
        private readonly Button go;
        private readonly Button tabIn = new Button();
        private readonly Button tabUp = new Button();
        private readonly CheckBox remember = new CheckBox();
        private Color glow = Color.FromArgb(240, 169, 58);
        private readonly LinkLabel show = new LinkLabel();

        private const int FieldW = 384;

        public LoginForm()
        {
            Text = "Nector";
            ClientSize = new Size(860, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = Theme.F(10);
            BackColor = Theme.Bg;
            ForeColor = Theme.Fg;

            BufferedPanel right = new BufferedPanel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Theme.Bg;
            right.Padding = new Padding(18, 30, 18, 30);
            Controls.Add(right);

            LampPanel lamp = new LampPanel();       // pull the cord to light the sign-in card
            lamp.Dock = DockStyle.Left;
            lamp.Width = 380;
            Controls.Add(lamp);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.Padding = new Padding(30, 18, 30, 6);
            flow.BackColor = Color.FromArgb(15, 23, 33);
            flow.Visible = false;                    // shown once the lamp is on
            flow.Dock = DockStyle.None;              // sized to its content and centred on the right
            flow.AutoSize = true;
            flow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flow.MinimumSize = new Size(444, 0);
            EventHandler centre = delegate
            {
                flow.Location = new Point(Math.Max(0, (right.Width - flow.Width) / 2), Math.Max(0, (right.Height - flow.Height) / 2));
            };
            flow.SizeChanged += centre;
            flow.VisibleChanged += centre;
            right.Resize += centre;
            flow.Paint += delegate(object o, PaintEventArgs pe)
            {
                using (Pen edge = new Pen(Theme.Line))
                    pe.Graphics.DrawRectangle(edge, 0, 0, flow.Width - 1, flow.Height - 1);
            };
            right.Controls.Add(flow);

            float lastLit = -1f;
            lamp.Toggled += delegate
            {
                if (lamp.On) { glow = lamp.Glow; Apply(false); right.Invalidate(); }
            };
            right.Paint += delegate(object o, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (lamp.Lit > 0.01f)
                {
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddEllipse(-420, right.Height / 2 - 420, 840, 840);
                        using (PathGradientBrush pb = new PathGradientBrush(gp))
                        {
                            pb.CenterColor = Color.FromArgb((int)(Math.Min(1f, lamp.Lit) * 70), glow);
                            pb.SurroundColors = new Color[] { Color.FromArgb(0, glow) };
                            g.FillPath(pb, gp);
                        }
                    }
                }
                if (!flow.Visible)
                {
                    string hint = "Pull the lamp's cord to sign in";
                    using (Font f = Theme.F(12))
                    {
                        Size sz = TextRenderer.MeasureText(hint, f);
                        TextRenderer.DrawText(g, hint, f, new Point((right.Width - sz.Width) / 2, right.Height / 2 - sz.Height / 2),
                            Color.FromArgb(90, 110, 130));
                    }
                }
            };
            lamp.Frame += delegate
            {
                if (Math.Abs(lamp.Lit - lastLit) > 0.004f) { lastLit = lamp.Lit; right.Invalidate(); }
                if (lamp.On && !flow.Visible && lamp.Lit > 0.55f) { flow.Visible = true; email.Focus(); }
                if (!lamp.On && flow.Visible) { flow.Visible = false; right.Invalidate(); }
                if (flow.Visible) centre(flow, EventArgs.Empty);   // keep the card in the middle
            };
            KeyPreview = true;                       // Space also pulls the cord while the card is hidden
            KeyDown += delegate(object o, KeyEventArgs ke)
            {
                if (!lamp.On && ke.KeyCode == Keys.Space) { lamp.Toggle(); ke.Handled = true; }
            };

            heading.AutoSize = true;
            heading.Font = Theme.F(22, FontStyle.Bold);
            heading.ForeColor = Theme.Fg;
            heading.Margin = new Padding(0, 0, 0, 2);
            flow.Controls.Add(heading);

            sub.AutoSize = true;
            sub.ForeColor = Theme.Muted;
            sub.Margin = new Padding(0, 0, 0, 14);
            flow.Controls.Add(sub);

            FlowLayoutPanel tabs = new FlowLayoutPanel();
            tabs.AutoSize = true;
            tabs.Margin = new Padding(0);
            AddTab(tabs, tabIn, "Sign In", false);
            AddTab(tabs, tabUp, "Sign Up", true);
            flow.Controls.Add(tabs);

            pass.UseSystemPasswordChar = true;
            confirm.UseSystemPasswordChar = true;

            show.Text = "Show";
            show.AutoSize = true;
            show.LinkColor = Theme.Accent;
            show.ActiveLinkColor = Theme.AccentHover;
            show.LinkBehavior = LinkBehavior.NeverUnderline;
            show.BackColor = Theme.Input;
            show.TextAlign = ContentAlignment.MiddleRight;
            show.Padding = new Padding(0, 3, 0, 0);
            show.LinkClicked += delegate
            {
                bool hide = !pass.UseSystemPasswordChar;
                pass.UseSystemPasswordChar = hide;
                confirm.UseSystemPasswordChar = hide;
                show.Text = hide ? "Show" : "Hide";
            };

            nameF = Theme.Field(name, FieldW, null);
            emailF = Theme.Field(email, FieldW, null);
            passF = Theme.Field(pass, FieldW, show);
            confirmF = Theme.Field(confirm, FieldW, null);

            AddField(flow, nameL, "Name", nameF);
            AddField(flow, emailL, "Email", emailF);
            AddField(flow, passL, "Password (8+ characters)", passF);

            error.ForeColor = Theme.Danger;
            error.AutoSize = false;
            error.Size = new Size(FieldW, 34);
            error.Margin = new Padding(0, 8, 0, 0);
            flow.Controls.Add(error);

            remember.Text = "Remember me";
            remember.Checked = true;
            remember.AutoSize = true;
            remember.ForeColor = Theme.Muted;
            flow.Controls.Add(remember);

            go = Ui.GreenButton("Sign In");
            go.AutoSize = false;
            go.Size = new Size(FieldW, 46);
            go.Font = Theme.F(11, FontStyle.Bold);
            go.Margin = new Padding(0, 4, 0, 0);
            go.Click += delegate { Submit(); };
            flow.Controls.Add(go);
            AcceptButton = go;

            Label note = new Label();
            note.Text = "Education only, not financial advice.";
            note.ForeColor = Theme.Muted;
            note.Font = Theme.F(8.5f);
            note.Size = new Size(FieldW, 24);
            note.Margin = new Padding(0, 8, 0, 0);
            flow.Controls.Add(note);

            Apply(true);
            Shown += delegate { email.Focus(); };
        }

        private static void AddField(FlowLayoutPanel flow, Label l, string text, Panel field)
        {
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = Theme.Muted;
            l.Font = Theme.F(9, FontStyle.Bold);
            l.Margin = new Padding(0, 10, 0, 4);
            flow.Controls.Add(l);
            field.Margin = new Padding(0);
            flow.Controls.Add(field);
        }

        private void AddTab(FlowLayoutPanel row, Button b, string text, bool signUp)
        {
            b.Text = text;
            b.Size = new Size(90, 32);
            b.Margin = new Padding(0, 0, 8, 0);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = Theme.F(10, FontStyle.Bold);
            b.Click += delegate { creating = signUp; Apply(true); };
            row.Controls.Add(b);
        }

        private void Apply(bool clearError)
        {
            nameL.Visible = nameF.Visible = creating;
            heading.Text = creating ? "Sign Up" : "Welcome";
            sub.Text = creating ? "Create an account to get started" : "Sign in to continue to your account";
            go.Text = creating ? "Create Account \u2192" : "Sign In \u2192";
            go.BackColor = glow;
            go.FlatAppearance.MouseOverBackColor = ControlPaint.Light(glow, 0.4f);
            go.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(glow, 0.05f);
            show.LinkColor = glow;
            tabIn.ForeColor = creating ? Theme.Muted : glow;
            tabUp.ForeColor = creating ? glow : Theme.Muted;
            if (clearError) error.Text = "";
        }

        private void Submit()
        {
            error.Text = "";
            try
            {
                Result = creating ? Db.SignUp(name.Text, email.Text, pass.Text, pass.Text)
                                  : Db.LogIn(email.Text, pass.Text);
                if (remember.Checked) Remember.Save(Result); else Remember.Clear();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                error.Text = Db.Describe(ex);
            }
        }
    }

    public class BufferedPanel : Panel
    {
        public BufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
    }

    /// <summary>
    /// A desk lamp with a cord that always swings a little (a pendulum). Click and release the cord to switch the lamp
    /// on or off. Lit goes from 0 (off) to 1 (on) smoothly; Frame fires on every animation step.
    /// </summary>
    public class LampPanel : BufferedPanel
    {
        public bool On;
        public float Lit;
        public event EventHandler Toggled;
        public event EventHandler Frame;

        private const float VW = 380f, VH = 640f;          // the lamp is drawn in this space and scaled to fit
        private const float Rest = 92f;                    // cord length
        private static readonly PointF Head = new PointF(205, 300);
        private const float Tilt = -25f;                   // degrees; the shade opens down and to the right
        private static readonly PointF CordTop = Rot(48, 9);
        private static readonly Color Gold = Color.FromArgb(214, 170, 60);

        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private double ang = 0.5, vel = 0, clock = 0;
        private float pull = 0, pullTarget = 0;
        private bool grabbed;
        private int colour;                               // 0 = off, then one per lamp colour
        private static readonly Color[] Colours =
        {
            Color.FromArgb(240, 169, 58), Color.FromArgb(34, 211, 230), Color.FromArgb(240, 48, 122),
            Color.FromArgb(34, 210, 122), Color.FromArgb(195, 208, 245)
        };
        public Color Glow = Colours[0];
        private readonly SoundPlayer click = MakeSound(false), hum = MakeSound(true);

        public LampPanel()
        {
            timer.Interval = 16;
            timer.Tick += delegate { Step(); };
            timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Stop(); timer.Dispose(); }
            base.Dispose(disposing);
        }

        private static PointF Rot(float lx, float ly)
        {
            double a = Tilt * Math.PI / 180.0;
            return new PointF((float)(Head.X + lx * Math.Cos(a) - ly * Math.Sin(a)),
                              (float)(Head.Y + lx * Math.Sin(a) + ly * Math.Cos(a)));
        }

        private static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(a.A + (int)((b.A - a.A) * t), a.R + (int)((b.R - a.R) * t),
                                  a.G + (int)((b.G - a.G) * t), a.B + (int)((b.B - a.B) * t));
        }

        private float Zoom { get { return Math.Max(0.1f, Math.Min(Width / VW, Height / VH)); } }
        private float OffX { get { return (Width - VW * Zoom) / 2f; } }
        private float OffY { get { return (Height - VH * Zoom) / 2f; } }

        private PointF Bead()
        {
            float len = Rest + pull;
            return new PointF(CordTop.X + len * (float)Math.Sin(ang), CordTop.Y + len * (float)Math.Cos(ang));
        }

        private PointF ToScreen(PointF p) { return new PointF(OffX + p.X * Zoom, OffY + p.Y * Zoom); }

        public void Toggle()
        {
            colour = (colour + 1) % (Colours.Length + 1);  // each pull: next colour, then off
            On = colour != 0;
            if (On) Glow = Colours[colour - 1];
            try { (On ? hum : click).Play(); } catch (Exception) { }   // a PC without sound still works
            if (On && Lit < 0.3f) Lit = 0.3f;
            vel += vel < 0 ? -1.6 : 1.6;                                    // the cord jerks when the lamp clicks
            if (Toggled != null) Toggled(this, EventArgs.Empty);
        }

        private void Step()
        {
            const double dt = 0.016;
            clock += dt;
            // pendulum: gravity, a little drag, and a gentle breeze so the cord never hangs still
            double breeze = grabbed ? 0 : 1.5 * Math.Sin(clock * 0.9) + 0.6 * Math.Sin(clock * 1.7 + 1.3);
            double acc = -11.0 * Math.Sin(ang) - 0.45 * vel + breeze;
            vel += acc * dt;
            ang += vel * dt;
            if (grabbed) vel = 0;
            pull += (pullTarget - pull) * 0.35f;
            float target = On ? 1f : 0f;
            Lit += (target - Lit) * 0.10f;
            if (Math.Abs(target - Lit) < 0.002f) Lit = target;
            Invalidate();
            if (Frame != null) Frame(this, EventArgs.Empty);
        }

        private bool HitBead(Point p)
        {
            PointF b = ToScreen(Bead());
            float dx = p.X - b.X, dy = p.Y - b.Y;
            float r = Math.Max(16f, 18f * Zoom);
            return dx * dx + dy * dy <= r * r;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (grabbed)
            {
                float drag = ((e.Y - OffY) / Zoom) - (CordTop.Y + Rest);
                pullTarget = Math.Max(14f, Math.Min(55f, drag));
                double side = ((e.X - OffX) / Zoom - CordTop.X) / (Rest + pullTarget);
                ang = Math.Max(-0.6, Math.Min(0.6, side));
                return;
            }
            Cursor = HitBead(e.Location) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && HitBead(e.Location)) { grabbed = true; pullTarget = 14f; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!grabbed) return;
            grabbed = false;
            pullTarget = 0f;
            Toggle();
        }

        // A switch click, with a short low hum when the lamp is lit, built in memory as a small WAV.
        private static SoundPlayer MakeSound(bool withHum)
        {
            const int rate = 22050;
            int n = rate * 4 / 10;
            MemoryStream ms = new MemoryStream();
            BinaryWriter w = new BinaryWriter(ms);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate;
                double v = t < 0.03 ? (Math.Sin(2 * Math.PI * 1800 * t) > 0 ? 0.12 : -0.12) * (1 - t / 0.03) : 0;
                if (withHum && t > 0.05) v += 0.2 * Math.Sin(2 * Math.PI * 120 * t) * Math.Exp(-(t - 0.05) * 9);
                w.Write((short)(v * 32767));
            }
            ms.Position = 0;
            return new SoundPlayer(ms);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = ClientRectangle;
            if (r.Width < 2 || r.Height < 2) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color dark = Color.FromArgb(8, 13, 20);
            using (LinearGradientBrush br = new LinearGradientBrush(r, Mix(dark, Mix(dark, Glow, 0.22f), Lit), dark, 80f))
                g.FillRectangle(br, r);

            // logo
            Rectangle logo = new Rectangle(36, 32, 40, 40);
            using (GraphicsPath gp = Theme.Round(logo, 11))
            using (SolidBrush b = new SolidBrush(Glow)) g.FillPath(b, gp);
            using (Font f = Theme.F(18, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            using (SolidBrush b = new SolidBrush(Theme.OnAccent))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("N", f, b, new RectangleF(logo.X, logo.Y, logo.Width, logo.Height), sf);
            }
            using (Font f = Theme.F(20, FontStyle.Bold))
                TextRenderer.DrawText(g, "Nector", f, new Point(84, 31), Color.White);
            using (Font f = Theme.F(9))
                TextRenderer.DrawText(g, "Forex study app", f, new Point(86, 59), Theme.Muted);

            g.TranslateTransform(OffX, OffY);
            g.ScaleTransform(Zoom, Zoom);

            // light spilling from the shade
            if (Lit > 0.01f)
            {
                PointF c = Rot(10, 150);
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(c.X - 260, c.Y - 260, 520, 520);
                    using (PathGradientBrush pb = new PathGradientBrush(gp))
                    {
                        pb.CenterColor = Color.FromArgb((int)(Math.Min(1f, Lit) * 120), Glow);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, Glow) };
                        g.FillPath(pb, gp);
                    }
                }
            }

            // base
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, 66, 552, 168, 34);
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(72, 540, 156, 36), Color.FromArgb(44, 48, 56), Color.FromArgb(18, 21, 26), 90f))
                g.FillEllipse(b, 72, 540, 156, 36);
            using (Pen p = new Pen(Gold, 2f)) g.DrawEllipse(p, 118, 546, 64, 16);

            // arms
            using (Pen arm = new Pen(Color.FromArgb(26, 30, 36), 8f))
            {
                arm.StartCap = LineCap.Round; arm.EndCap = LineCap.Round;
                g.DrawLine(arm, 150, 552, 118, 400);
                g.DrawLine(arm, 118, 400, Head.X, Head.Y);
            }
            using (Pen shine = new Pen(Color.FromArgb(70, 78, 90), 1.5f))
            {
                g.DrawLine(shine, 148, 552, 116, 400);
                g.DrawLine(shine, 116, 400, Head.X - 2, Head.Y);
            }

            // shade
            GraphicsState gs = g.Save();
            g.TranslateTransform(Head.X, Head.Y);
            g.RotateTransform(Tilt);
            using (GraphicsPath dome = new GraphicsPath())
            {
                dome.AddArc(-70, -62, 140, 124, 180, 180);
                dome.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-70, -62, 140, 64), Color.FromArgb(44, 48, 56), Color.FromArgb(16, 19, 24), 90f))
                    g.FillPath(b, dome);
            }
            Color inside = Mix(Color.FromArgb(18, 24, 28), Mix(Color.White, Glow, 0.2f), Lit);
            using (SolidBrush b = new SolidBrush(inside)) g.FillEllipse(b, -70, -12, 140, 24);
            using (Pen p = new Pen(Mix(Gold, Color.FromArgb(255, 226, 140), Lit), 3f)) g.DrawEllipse(p, -70, -12, 140, 24);
            if (Lit > 0.01f)
            {
                using (GraphicsPath bulb = new GraphicsPath())
                {
                    bulb.AddEllipse(-34, -8, 68, 22);
                    using (PathGradientBrush pb = new PathGradientBrush(bulb))
                    {
                        pb.CenterColor = Color.FromArgb((int)(Math.Min(1f, Lit) * 255), 255, 255, 235);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 235) };
                        g.FillPath(pb, bulb);
                    }
                }
            }
            g.Restore(gs);

            // joints
            foreach (PointF j in new PointF[] { new PointF(150, 552), new PointF(118, 400), Head })
            {
                using (SolidBrush b = new SolidBrush(Gold)) g.FillEllipse(b, j.X - 8, j.Y - 8, 16, 16);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(30, 34, 40))) g.FillEllipse(b, j.X - 3, j.Y - 3, 6, 6);
            }

            // cord: swings like a pendulum, bends a little with its speed
            PointF end = Bead();
            float bend = (float)(-vel * 4.0);
            PointF mid = new PointF((CordTop.X + end.X) / 2f + bend, (CordTop.Y + end.Y) / 2f);
            PointF c1 = new PointF(CordTop.X + (mid.X - CordTop.X) * 2f / 3f, CordTop.Y + (mid.Y - CordTop.Y) * 2f / 3f);
            PointF c2 = new PointF(end.X + (mid.X - end.X) * 2f / 3f, end.Y + (mid.Y - end.Y) * 2f / 3f);
            using (Pen cord = new Pen(Color.FromArgb(200, 170, 70), 2f)) g.DrawBezier(cord, CordTop, c1, c2, end);
            if (Lit > 0.01f)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(Math.Min(1f, Lit) * 70), Glow)))
                    g.FillEllipse(b, end.X - 13, end.Y - 13, 26, 26);
                using (Pen p = new Pen(Color.FromArgb((int)(Math.Min(1f, Lit) * 200), Glow), 2f))
                    g.DrawEllipse(p, end.X - 11, end.Y - 11, 22, 22);
            }
            using (SolidBrush b = new SolidBrush(Gold)) g.FillEllipse(b, end.X - 6, end.Y - 6, 12, 12);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 255, 240, 190))) g.FillEllipse(b, end.X - 3, end.Y - 4, 4, 4);

            g.ResetTransform();
            if (!On)
            {
                string hint = "Pull the cord, or press Space";
                using (Font f = Theme.F(9.5f))
                {
                    Size sz = TextRenderer.MeasureText(hint, f);
                    TextRenderer.DrawText(g, hint, f, new Point((Width - sz.Width) / 2, Height - 40), Theme.Muted);
                }
            }
        }
    }
}
