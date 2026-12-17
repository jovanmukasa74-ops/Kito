using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NectorPC
{
    public class QuizControl : UserControl
    {
        private readonly Session s;
        private List<Question> qs = new List<Question>();
        private bool full;
        private int n, score, pick = -1;
        private readonly Label header = new Label();
        private readonly ProgressStrip strip = new ProgressStrip();
        private readonly Label question = new Label();
        private readonly Button[] opts = new Button[3];
        private readonly Button next;
        private readonly Label result = new Label();
        private readonly Label bestL = new Label();
        private readonly Button retake;

        public QuizControl(Session session)
        {
            s = session;
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.AutoScroll = true;
            flow.Padding = new Padding(8, 4, 8, 8);
            Controls.Add(flow);

            header.AutoSize = true;
            header.ForeColor = SystemColors.GrayText;
            flow.Controls.Add(header);
            strip.Width = 560;
            strip.Margin = new Padding(3, 4, 3, 14);
            flow.Controls.Add(strip);

            question.Font = Theme.F(15, FontStyle.Bold);
            question.Size = new Size(560, 96);
            flow.Controls.Add(question);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Button b = new Button();
                b.Size = new Size(560, 56);
                b.Tag = "option";
                b.Padding = new Padding(14, 0, 0, 0);
                b.Margin = new Padding(3, 3, 3, 8);
                b.Font = Theme.F(11);
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.FlatStyle = FlatStyle.Flat;
                b.BackColor = Theme.Panel2;
                b.UseVisualStyleBackColor = false;
                b.Click += delegate { Choose(idx); };
                opts[i] = b;
                flow.Controls.Add(b);
            }

            next = Ui.GreenButton("Next");
            next.Click += delegate { Advance(); };
            flow.Controls.Add(next);

            result.Font = Theme.F(32, FontStyle.Bold);
            result.ForeColor = Theme.Accent;
            result.AutoSize = true;
            flow.Controls.Add(result);
            bestL.AutoSize = true;
            bestL.ForeColor = SystemColors.GrayText;
            flow.Controls.Add(bestL);
            retake = Ui.GreenButton("Retake");
            retake.Click += delegate { Start(qs, full); };
            flow.Controls.Add(retake);

            Resize += delegate
            {
                int w = Math.Max(280, ClientSize.Width - 60);
                question.Width = w;
                strip.Width = w;
                foreach (Button b in opts) b.Width = w;
            };
            Render();
        }

        public void Start(List<Question> questions, bool isFull)
        {
            qs = questions;
            full = isFull;
            n = 0; score = 0; pick = -1;
            Render();
        }

        private void Choose(int i)
        {
            if (pick != -1 || n >= qs.Count) return;
            pick = i;
            if (i == qs[n].a) score++;
            Render();
        }

        private void Advance()
        {
            n++;
            pick = -1;
            if (n >= qs.Count && full)
                Ui.Safe(this, delegate { s.SetBest(score * 100 / qs.Count); });
            Render();
        }

        private void Render()
        {
            bool finished = n >= qs.Count;
            header.Visible = question.Visible = next.Visible = strip.Visible = !finished;
            foreach (Button b in opts) b.Visible = !finished;
            result.Visible = retake.Visible = finished;
            bestL.Visible = finished && full;

            if (qs.Count == 0)
            {
                header.Visible = question.Visible = next.Visible = false;
                foreach (Button b in opts) b.Visible = false;
                result.Visible = true;
                result.Text = "No questions found.";
                retake.Visible = false;
                return;
            }
            if (finished)
            {
                result.Text = score + " / " + qs.Count;
                bestL.Text = "Best full test: " + s.Best + "%";
                return;
            }
            Question q = qs[n];
            header.Text = "Question " + (n + 1) + " of " + qs.Count;
            strip.Value = (double)n / qs.Count;
            question.Text = q.q;
            string[] letters = new string[] { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                Button b = opts[i];
                b.Visible = i < q.o.Count;
                if (i >= q.o.Count) continue;
                b.Text = letters[i] + ".  " + q.o[i];
                b.BackColor = Theme.Panel2;
                b.FlatAppearance.MouseOverBackColor = pick == -1 ? Theme.Hover : Theme.Panel2;
                if (pick != -1)
                {
                    if (i == q.a) b.BackColor = Color.FromArgb(24, 96, 74);
                    else if (i == pick) b.BackColor = Theme.DangerDim;
                    b.FlatAppearance.MouseOverBackColor = b.BackColor;
                }
            }
            next.Visible = pick != -1;
        }
    }

    public class QuizDialog : Form
    {
        public QuizDialog(Session s, string title, List<Question> qs)
        {
            Text = title;
            ClientSize = new Size(680, 500);
            StartPosition = FormStartPosition.CenterParent;
            QuizControl q = new QuizControl(s);
            q.Dock = DockStyle.Fill;
            Controls.Add(q);
            q.Start(qs, false);
            Theme.Apply(this);
        }
    }
}
