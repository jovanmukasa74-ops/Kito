using System;
using System.Drawing;
using System.Windows.Forms;

namespace NectorPC
{
    public class ProfileTab : UserControl
    {
        private readonly Session s;
        private readonly Label lessons = new Label(), practical = new Label(), best = new Label();
        private readonly ProgressStrip lessonsBar = new ProgressStrip(), practicalBar = new ProgressStrip(), bestBar = new ProgressStrip();
        public event EventHandler LogOutClicked;
        public event EventHandler AccountDeleted;

        public ProfileTab(Session session)
        {
            s = session;
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.LeftToRight;
            flow.WrapContents = true;
            flow.AutoScroll = true;
            Controls.Add(flow);

            // identity card
            Card id = new Card();
            id.Size = new Size(818, 100);
            id.Margin = new Padding(0, 0, 0, 16);
            Avatar av = new Avatar(s.User.Name, 60);
            av.Location = new Point(20, 20);
            Label name = new Label();
            name.Text = s.User.Name;
            name.Font = Theme.F(16, FontStyle.Bold);
            name.AutoSize = true;
            name.Location = new Point(96, 20);
            Label mail = new Label();
            mail.Text = s.User.Email;
            mail.ForeColor = Theme.Muted;
            mail.AutoSize = true;
            mail.Location = new Point(98, 56);
            id.Controls.Add(av);
            id.Controls.Add(name);
            id.Controls.Add(mail);
            flow.Controls.Add(id);
            flow.SetFlowBreak(id, true);

            // three stat cards
            flow.Controls.Add(StatCard("LESSONS READ", lessons, lessonsBar, true));
            flow.Controls.Add(StatCard("PRACTICAL DONE", practical, practicalBar, true));
            flow.Controls.Add(StatCard("BEST FULL TEST", best, bestBar, false));

            // buttons
            FlowLayoutPanel btns = new FlowLayoutPanel();
            btns.AutoSize = true;
            btns.Margin = new Padding(0, 8, 0, 0);

            Button logout = new Button();
            logout.Text = "Log out";
            logout.AutoSize = true;
            logout.Padding = new Padding(14, 5, 14, 5);
            logout.Click += delegate { if (LogOutClicked != null) LogOutClicked(this, EventArgs.Empty); };
            btns.Controls.Add(logout);

            Button del = new Button();
            del.Text = "Delete account and data";
            del.AutoSize = true;
            del.Padding = new Padding(14, 5, 14, 5);
            del.Tag = "danger";
            del.Click += delegate
            {
                if (MessageBox.Show(this, "Delete this account and all its progress from the database?", "Nector",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                try
                {
                    Db.DeleteAccount(s.User.Id);
                    if (AccountDeleted != null) AccountDeleted(this, EventArgs.Empty);
                }
                catch (Exception ex) { MessageBox.Show(this, Db.Describe(ex), "Nector"); }
            };
            btns.Controls.Add(del);
            flow.Controls.Add(btns);

            s.Changed += delegate { UpdateStats(); };
            UpdateStats();
        }

        private static Card StatCard(string caption, Label big, ProgressStrip strip, bool gap)
        {
            Card c = new Card();
            c.Size = new Size(262, 124);
            c.Margin = new Padding(0, 0, gap ? 16 : 0, 16);
            Label cap = new Label();
            cap.Text = caption;
            cap.ForeColor = Theme.Muted;
            cap.Font = Theme.F(8.5f, FontStyle.Bold);
            cap.AutoSize = true;
            cap.Location = new Point(18, 16);
            big.Font = Theme.F(22, FontStyle.Bold);
            big.ForeColor = Theme.Fg;
            big.AutoSize = true;
            big.Location = new Point(16, 40);
            strip.Location = new Point(18, 94);
            strip.Width = 226;
            c.Controls.Add(cap);
            c.Controls.Add(big);
            c.Controls.Add(strip);
            return c;
        }

        public void UpdateStats()
        {
            int ln = AppData.Lessons.Count, pn = AppData.Practicals.Count;
            int pd = s.PracticalDone();
            lessons.Text = s.Done.Count + " / " + ln;
            practical.Text = pd + " / " + pn;
            best.Text = s.Best + "%";
            lessonsBar.Value = ln == 0 ? 0 : (double)s.Done.Count / ln;
            practicalBar.Value = pn == 0 ? 0 : (double)pd / pn;
            bestBar.Value = s.Best / 100.0;
        }
    }
}
