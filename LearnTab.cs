using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NectorPC
{
    public class LearnTab : UserControl
    {
        private readonly Session s;
        private readonly RadioButton rbLessons = new RadioButton();
        private readonly RadioButton rbPractical = new RadioButton();
        private readonly ListBox list = new ListBox();
        private readonly Panel host = new Panel();

        // lesson view
        private readonly TableLayoutPanel lessonPanel = new TableLayoutPanel();
        private readonly Label lTitle = new Label();
        private readonly TextBox lBody = new TextBox();
        private readonly Button lQuiz = Ui.GreenButton("Take quiz for this lesson");
        private readonly Button lRead = new Button();

        // practical view
        private readonly TableLayoutPanel pracPanel = new TableLayoutPanel();
        private readonly Label pTitle = new Label();
        private readonly Label pMeta = new Label();
        private readonly RichTextBox pBody = new RichTextBox();
        private readonly Panel pChecksBox = new Card();
        private readonly CheckedListBox pChecks = new CheckedListBox();
        private readonly Button pOpen = Ui.GreenButton("Open tab");
        private readonly Label pDone = new Label();

        private Card bodyCard;
        private Control wv;
        private object coreWv;
        private bool wvStarted;
        private bool busy;
        private Lesson curLesson;
        private Practical curPrac;

        public LearnTab(Session session)
        {
            s = session;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowCount = 1;
            root.BackColor = Theme.Bg;
            Controls.Add(root);

            // left side
            TableLayoutPanel left = new TableLayoutPanel();
            left.Dock = DockStyle.Fill;
            left.RowCount = 2;
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            FlowLayoutPanel toggles = new FlowLayoutPanel();
            toggles.AutoSize = true;
            rbLessons.Text = "Lessons (" + AppData.Lessons.Count + ")";
            rbPractical.Text = "Practical (" + AppData.Practicals.Count + ")";
            rbLessons.AutoSize = rbPractical.AutoSize = true;
            rbLessons.Appearance = rbPractical.Appearance = Appearance.Button;
            rbLessons.TextAlign = rbPractical.TextAlign = ContentAlignment.MiddleCenter;
            rbLessons.Padding = rbPractical.Padding = new Padding(10, 3, 10, 3);
            rbLessons.Margin = new Padding(0, 0, 8, 8);
            rbPractical.Margin = new Padding(0, 0, 0, 8);
            rbLessons.Checked = true;
            toggles.Controls.Add(rbLessons);
            toggles.Controls.Add(rbPractical);
            left.Controls.Add(toggles);
            list.Dock = DockStyle.Fill;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = 38;
            list.DrawItem += Theme.DrawListItem;
            left.Controls.Add(list);
            root.Controls.Add(left);

            // right side
            host.Dock = DockStyle.Fill;
            host.Padding = new Padding(22, 0, 0, 0);
            root.Controls.Add(host);
            BuildLessonPanel();
            BuildPracticalPanel();
            host.Controls.Add(lessonPanel);
            host.Controls.Add(pracPanel);

            Theme.Apply(this);
            rbLessons.CheckedChanged += delegate { SwitchMode(); };
            list.SelectedIndexChanged += delegate { if (!busy) ShowSelected(); };
            s.Changed += delegate { RefreshList(); };
            SwitchMode();
            VisibleChanged += delegate
            {
                if (Visible && !wvStarted) { wvStarted = true; StartWebView(); }
            };
        }

        private static string ViewerPath
        {
            get { return Path.Combine(AppData.DataDir, "lesson_viewer.html"); }
        }

        private string ViewerUri(int id)
        {
            return new Uri(ViewerPath).AbsoluteUri + "#" + id;
        }

        private void NavigateLesson()
        {
            if (coreWv == null || curLesson == null) return;
            try { WebView2Setup.Navigate(coreWv, ViewerUri(curLesson.id)); } catch (Exception) { }
        }

        // Shows the illustrated lesson page inside the app with Edge WebView2 (loaded at run time, like the Trade tab).
        // If WebView2 is not available the plain text lesson stays visible.
        private async void StartWebView()
        {
            try
            {
                if (!File.Exists(ViewerPath)) return;
                if (!await WebView2Setup.EnsureAsync(this)) return;
                Tuple<Control, object> r = await WebView2Setup.CreateViewAsync(bodyCard, Theme.Bg);
                wv = r.Item1;
                coreWv = r.Item2;
                lBody.Visible = false;
                NavigateLesson();
            }
            catch (Exception ex)
            {
                Exception e = ex;
                while (e.InnerException != null) e = e.InnerException;
                lBody.Text = "The illustrated lesson could not start: " + e.Message + "\r\n\r\nClose and reopen the Learn tab to try again.\r\n\r\n" + (curLesson != null ? curLesson.c : "");
            }
        }

        private void BuildLessonPanel()
        {
            lessonPanel.Dock = DockStyle.Fill;
            lessonPanel.RowCount = 3;
            lessonPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            lessonPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            lessonPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            lTitle.Font = Ui.Bold(Font, 14);
            lTitle.AutoSize = true;
            lTitle.MaximumSize = new Size(760, 0);
            lTitle.Padding = new Padding(0, 8, 0, 8);
            lBody.Multiline = true;
            lBody.ReadOnly = true;
            lBody.ScrollBars = ScrollBars.Vertical;
            lBody.Dock = DockStyle.Fill;
            lBody.Font = Theme.F(11);
            lBody.BackColor = Theme.Panel;
            FlowLayoutPanel btns = new FlowLayoutPanel();
            btns.AutoSize = true;
            lRead.AutoSize = true;
            lRead.Padding = new Padding(14, 6, 14, 6);
            lQuiz.Click += delegate
            {
                if (curLesson == null) return;
                List<Question> qs = AppData.Questions.Where(q => q.l == curLesson.id).ToList();
                if (qs.Count == 0) { MessageBox.Show(this, "There are no quiz questions for this lesson.", "Nector"); return; }
                using (QuizDialog d = new QuizDialog(s, curLesson.t, qs)) d.ShowDialog(this);
            };
            lRead.Click += delegate
            {
                if (curLesson == null) return;
                bool on = !s.Done.Contains(curLesson.id);
                Ui.Safe(this, delegate { s.SetDone(curLesson.id, on); });
                UpdateReadButton();
            };
            btns.Controls.Add(lQuiz);
            btns.Controls.Add(lRead);
            lessonPanel.Controls.Add(lTitle);
            bodyCard = new Card();
            bodyCard.Dock = DockStyle.Fill;
            bodyCard.Padding = new Padding(20, 16, 14, 16);
            bodyCard.Controls.Add(lBody);
            lessonPanel.Controls.Add(bodyCard);
            lessonPanel.Controls.Add(btns);
        }

        private void BuildPracticalPanel()
        {
            pracPanel.Dock = DockStyle.Fill;
            pracPanel.RowCount = 5;
            pracPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pracPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pracPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            pracPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 170));
            pracPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pTitle.Font = Ui.Bold(Font, 14);
            pTitle.AutoSize = true;
            pTitle.MaximumSize = new Size(760, 0);
            pTitle.Padding = new Padding(0, 8, 0, 0);
            pMeta.AutoSize = true;
            pMeta.ForeColor = SystemColors.GrayText;
            pBody.ReadOnly = true;
            pBody.Dock = DockStyle.Fill;
            pBody.BackColor = Theme.Panel;
            pBody.BorderStyle = BorderStyle.None;
            pChecksBox.Dock = DockStyle.Fill;
            pChecksBox.Padding = new Padding(16, 10, 12, 10);
            pChecksBox.Margin = new Padding(0, 10, 0, 6);
            pChecks.Dock = DockStyle.Fill;
            pChecks.CheckOnClick = true;
            pChecks.BorderStyle = BorderStyle.None;
            pChecks.BackColor = Theme.Panel;
            Label hc = new Label();
            hc.Text = "CHECK YOURSELF";
            hc.Font = Theme.F(8.5f, FontStyle.Bold);
            hc.ForeColor = Theme.Muted;
            hc.Dock = DockStyle.Top;
            hc.Height = 24;
            pChecksBox.Controls.Add(pChecks);
            pChecksBox.Controls.Add(hc);
            pChecks.ItemCheck += delegate(object sender, ItemCheckEventArgs e)
            {
                if (busy || curPrac == null) return;
                string key = curPrac.id + "." + e.Index;
                bool on = e.NewValue == CheckState.Checked;
                Ui.Safe(this, delegate { s.SetCheck(key, on); });
                BeginInvoke((Action)UpdatePracticalDone);
            };
            FlowLayoutPanel btns = new FlowLayoutPanel();
            btns.AutoSize = true;
            pOpen.Click += delegate
            {
                if (curPrac != null) s.GoToTab(curPrac.tab == "Calculator" ? 2 : 3);
            };
            pDone.AutoSize = true;
            pDone.ForeColor = Ui.Green;
            pDone.Font = Ui.Bold(Font, 10);
            pDone.Margin = new Padding(12, 8, 3, 3);
            btns.Controls.Add(pOpen);
            btns.Controls.Add(pDone);
            pracPanel.Controls.Add(pTitle);
            pracPanel.Controls.Add(pMeta);
            Card pCard = new Card();
            pCard.Dock = DockStyle.Fill;
            pCard.Padding = new Padding(20, 14, 14, 14);
            pCard.Controls.Add(pBody);
            pracPanel.Controls.Add(pCard);
            pracPanel.Controls.Add(pChecksBox);
            pracPanel.Controls.Add(btns);
        }

        private void SwitchMode()
        {
            bool lessons = rbLessons.Checked;
            lessonPanel.Visible = lessons;
            pracPanel.Visible = !lessons;
            busy = true;
            list.Items.Clear();
            if (lessons) foreach (Lesson l in AppData.Lessons) list.Items.Add(ListText(l));
            else foreach (Practical p in AppData.Practicals) list.Items.Add(ListText(p));
            busy = false;
            if (list.Items.Count > 0) list.SelectedIndex = 0;
        }

        private string ListText(Lesson l) { return (s.Done.Contains(l.id) ? "\u2713  " : "      ") + l.t; }
        private string ListText(Practical p) { return (s.IsComplete(p) ? "\u2713  " : "      ") + p.t; }

        private void RefreshList()
        {
            busy = true;
            int idx = list.SelectedIndex;
            list.BeginUpdate();
            for (int i = 0; i < list.Items.Count; i++)
            {
                list.Items[i] = rbLessons.Checked ? ListText(AppData.Lessons[i]) : ListText(AppData.Practicals[i]);
            }
            list.EndUpdate();
            list.SelectedIndex = idx;
            busy = false;
        }

        private void ShowSelected()
        {
            int i = list.SelectedIndex;
            if (i < 0) return;
            if (rbLessons.Checked)
            {
                curLesson = AppData.Lessons[i];
                lTitle.Text = curLesson.t;
                lBody.Text = curLesson.c.Replace("\r\n", "\n").Replace("\n", "\r\n");
                NavigateLesson();
                UpdateReadButton();
            }
            else
            {
                curPrac = AppData.Practicals[i];
                pTitle.Text = curPrac.t;
                pMeta.Text = curPrac.level + "  -  about " + curPrac.mins + " minutes  -  " + curPrac.tab + " tab";
                pBody.Clear();
                AddHeading("Goal");
                AddText(curPrac.goal);
                AddHeading("Steps");
                for (int k = 0; k < curPrac.steps.Count; k++) AddText((k + 1) + ".  " + curPrac.steps[k]);
                AddHeading("Worked example");
                AddText(curPrac.example);
                AddText("");
                AddText("Practice account only. This is education, not financial advice.");
                pBody.SelectionStart = 0;
                pBody.ScrollToCaret();
                pOpen.Text = "Open the " + curPrac.tab + " tab";
                busy = true;
                pChecks.Items.Clear();
                for (int k = 0; k < curPrac.checks.Count; k++)
                    pChecks.Items.Add(curPrac.checks[k], s.Checks.Contains(curPrac.id + "." + k));
                busy = false;
                UpdatePracticalDone();
            }
        }

        private void AddHeading(string text)
        {
            pBody.SelectionStart = pBody.TextLength;
            pBody.SelectionFont = new Font(pBody.Font, FontStyle.Bold);
            pBody.AppendText(text + "\r\n");
            pBody.SelectionFont = pBody.Font;
        }

        private void AddText(string text)
        {
            pBody.SelectionStart = pBody.TextLength;
            pBody.SelectionFont = pBody.Font;
            pBody.AppendText(text + "\r\n");
        }

        private void UpdateReadButton()
        {
            lRead.Text = s.Done.Contains(curLesson.id) ? "Mark as not read" : "Mark as read";
        }

        private void UpdatePracticalDone()
        {
            pDone.Text = (curPrac != null && s.IsComplete(curPrac)) ? "\u2713 Practical lesson complete" : "";
        }
    }
}
