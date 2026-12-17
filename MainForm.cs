using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NectorPC
{
    public class MainForm : Form
    {
        public bool LoggedOut;
        private readonly Session s;
        private readonly Panel pages = new Panel();
        private readonly List<Control> pageList = new List<Control>();
        private readonly List<NavItem> navs = new List<NavItem>();
        private readonly Label title = new Label();
        private readonly Label subtitle = new Label();

        private const int OlympPage = 5, Mt5Page = 6;
        private int current;
        private bool tabWasDown;
        private readonly Timer tabKey = new Timer();

        // The trading sites run in their own browser process, so the form never receives their key presses.
        // Reading the keyboard state works wherever the cursor is.
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        private static readonly string[] Titles = new string[] { "Learn", "Quiz", "Calculator", "Trade", "Signals", "Olymp Trade", "MetaTrader 5", "Profile" };
        private static readonly string[] Subs = new string[]
        {
            "Lessons and practical exercises",
            "Test yourself with the full question bank",
            "Pip value, margin, risk and position size",
            "Practice terminal with virtual money",
            "Chat with the signal bot for 1-minute BUY / SELL readings",
            "Your Olymp Trade chart: signals open the pair for you, you press the trade",
            "MetaTrader 5 web terminal: the signal pair is selected here too, you press the trade",
            "Your account and progress"
        };

        public MainForm(Session session)
        {
            s = session;
            Text = "Nector - Forex study";
            ClientSize = new Size(1200, 740);
            MinimumSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterScreen;
            Font = Theme.F(10);
            BackColor = Theme.Bg;
            ForeColor = Theme.Fg;

            // ----- content area (header + pages) -----
            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Bg;

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 78;
            header.BackColor = Theme.Bg;
            title.AutoSize = true;
            title.Font = Theme.F(18, FontStyle.Bold);
            title.ForeColor = Theme.Fg;
            title.Location = new Point(28, 12);
            subtitle.AutoSize = true;
            subtitle.ForeColor = Theme.Muted;
            subtitle.Location = new Point(30, 46);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            pages.Dock = DockStyle.Fill;
            pages.BackColor = Theme.Bg;
            content.Controls.Add(pages);   // Fill control first ...
            content.Controls.Add(header);  // ... then the Top one
            Controls.Add(content);

            // ----- sidebar -----
            Panel side = new Panel();
            side.Dock = DockStyle.Left;
            side.Width = 220;
            side.BackColor = Theme.Sidebar;
            side.Paint += delegate(object o, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, side.Width - 1, 0, side.Width - 1, side.Height);
            };
            Controls.Add(side);

            Panel brand = new Panel();
            brand.Location = new Point(0, 0);
            brand.Size = new Size(219, 88);
            brand.BackColor = Theme.Sidebar;
            brand.Paint += PaintBrand;
            side.Controls.Add(brand);

            // ----- pages -----
            QuizControl quiz = new QuizControl(s);
            quiz.Dock = DockStyle.Fill;
            quiz.Start(AppData.Questions, true);
            ProfileTab profile = new ProfileTab(s);
            profile.LogOutClicked += delegate { LoggedOut = true; Close(); };
            profile.AccountDeleted += delegate { LoggedOut = true; Close(); };

            AddPage(new LearnTab(s), new Padding(28, 4, 28, 20), side);
            AddPage(quiz, new Padding(28, 4, 28, 20), side);
            AddPage(new CalcTab(), new Padding(28, 4, 28, 20), side);
            AddPage(new TradeTab(), new Padding(0), side);
            AddPage(new SignalTab(), new Padding(28, 4, 28, 20), side);
            AddPage(new OlympTab(s), new Padding(0), side);
            AddPage(new OlympTab(s, "MetaTrader 5", "https://trade.mql5.com/trade", "_mt5", false), new Padding(0), side);
            AddPage(profile, new Padding(28, 4, 28, 20), side);

            // ----- user chip at the bottom of the sidebar -----
            Panel user = new Panel();
            user.Dock = DockStyle.Bottom;
            user.Height = 84;
            user.BackColor = Theme.Sidebar;
            user.Paint += delegate(object o, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 16, 0, user.Width - 16, 0);
            };
            Avatar av = new Avatar(s.User.Name, 40);
            av.Location = new Point(18, 22);
            Label nm = new Label();
            nm.Text = s.User.Name;
            nm.AutoEllipsis = true;
            nm.Font = Theme.F(10, FontStyle.Bold);
            nm.ForeColor = Theme.Fg;
            nm.Size = new Size(140, 22);
            nm.Location = new Point(68, 20);
            LinkLabel lo = new LinkLabel();
            lo.Tag = "keep";
            lo.Text = "Log out";
            lo.AutoSize = true;
            lo.LinkColor = Theme.Muted;
            lo.ActiveLinkColor = Theme.Fg;
            lo.LinkBehavior = LinkBehavior.HoverUnderline;
            lo.Font = Theme.F(9);
            lo.Location = new Point(68, 44);
            lo.LinkClicked += delegate { LoggedOut = true; Close(); };
            user.Controls.Add(av);
            user.Controls.Add(nm);
            user.Controls.Add(lo);
            side.Controls.Add(user);

            content.BringToFront();
            s.GoToTab = delegate(int i) { SelectPage(i); };
            Theme.Apply(this);
            for (int k = 1; k < pageList.Count; k++) pageList[k].Parent.Visible = false;
            SelectPage(OlympTab.AutoScanOnOpen ? (OlympTab.AutoScanPlatform == "mt5" ? 6 : 5) : 0);   // 5 = Olymp Trade, 6 = MetaTrader 5: it starts scanning as soon as it loads

            // open both trading sites straight away and keep them open
            Shown += delegate
            {
                ((OlympTab)pageList[OlympPage]).Preload();
                ((OlympTab)pageList[Mt5Page]).Preload();
            };
            tabKey.Interval = 30;
            tabKey.Tick += delegate { CheckTabKey(); };
            tabKey.Start();
            FormClosed += delegate { tabKey.Dispose(); };
        }

        // Tab switches between Olymp Trade and MetaTrader 5. Shift+Tab, Ctrl+Tab and Alt+Tab are left alone.
        private void CheckTabKey()
        {
            bool down = (GetAsyncKeyState((int)Keys.Tab) & 0x8000) != 0;
            bool pressed = down && !tabWasDown;
            tabWasDown = down;
            if (!pressed || (current != OlympPage && current != Mt5Page)) return;
            if (GetForegroundWindow() != Handle || ModifierKeys != Keys.None) return;
            SelectPage(current == OlympPage ? Mt5Page : OlympPage);
            ((OlympTab)pageList[current]).FocusSite();
        }

        private void AddPage(Control page, Padding pad, Panel side)
        {
            int i = pageList.Count;
            Panel wrap = new Panel();
            wrap.Dock = DockStyle.Fill;
            wrap.Padding = pad;
            wrap.BackColor = Theme.Bg;
            page.Dock = DockStyle.Fill;
            wrap.Controls.Add(page);
            pages.Controls.Add(wrap);
            pageList.Add(page);

            NavItem n = new NavItem(Titles[i]);
            n.Location = new Point(0, 100 + i * 48);
            n.Width = 219;
            n.Click += delegate { SelectPage(i); };
            side.Controls.Add(n);
            navs.Add(n);
        }

        private void SelectPage(int i)
        {
            if (i < 0 || i >= pageList.Count) return;
            current = i;
            for (int k = 0; k < pageList.Count; k++)
            {
                pageList[k].Parent.Visible = (k == i);
                navs[k].Active = (k == i);
            }
            title.Text = Titles[i];
            subtitle.Text = Subs[i];
        }

        private static void PaintBrand(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle logo = new Rectangle(20, 26, 36, 36);
            using (GraphicsPath gp = Theme.Round(logo, 10))
            using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, gp);
            using (Font f = Theme.F(16, FontStyle.Bold))
            using (StringFormat sf = new StringFormat())
            using (SolidBrush b = new SolidBrush(Theme.OnAccent))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("N", f, b, new RectangleF(logo.X, logo.Y, logo.Width, logo.Height), sf);
            }
            using (Font f = Theme.F(15, FontStyle.Bold))
                TextRenderer.DrawText(g, "Nector", f, new Point(64, 22), Color.White);
            using (Font f = Theme.F(8.5f))
                TextRenderer.DrawText(g, "Forex study", f, new Point(66, 46), Theme.Muted);
        }
    }
}
