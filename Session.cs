using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace NectorPC
{
    /// <summary>The logged-in user and their progress, kept in step with the MySQL database.</summary>
    public class Session
    {
        public readonly Account User;
        public readonly HashSet<int> Done;
        public readonly HashSet<string> Checks;
        public int Best;
        public Action<int> GoToTab = delegate { };
        public event EventHandler Changed;

        public Session(Account a)
        {
            User = a;
            Done = Db.LoadDone(a.Id);
            Checks = Db.LoadChecks(a.Id);
            Best = Db.GetBest(a.Id);
        }

        private void Raise() { if (Changed != null) Changed(this, EventArgs.Empty); }

        public bool IsComplete(Practical p)
        {
            for (int i = 0; i < p.checks.Count; i++)
                if (!Checks.Contains(p.id + "." + i)) return false;
            return true;
        }

        public int PracticalDone()
        {
            int n = 0;
            foreach (Practical p in AppData.Practicals) if (IsComplete(p)) n++;
            return n;
        }

        public void SetDone(int lessonId, bool on)
        {
            Db.SetDone(User.Id, lessonId, on);
            if (on) Done.Add(lessonId); else Done.Remove(lessonId);
            Raise();
        }

        public void SetCheck(string key, bool on)
        {
            Db.SetCheck(User.Id, key, on);
            if (on) Checks.Add(key); else Checks.Remove(key);
            Raise();
        }

        public void SetBest(int pct)
        {
            if (pct <= Best) return;
            Db.SetBest(User.Id, pct);
            Best = pct;
            Raise();
        }
    }

    public static class Ui
    {
        public static readonly System.Drawing.Color Green = Theme.Accent;

        public static void Safe(IWin32Window owner, Action a)
        {
            try { a(); }
            catch (Exception ex)
            {
                MessageBox.Show(owner, Db.Describe(ex), "Nector", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public static Button GreenButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Padding = new Padding(14, 6, 14, 6);
            b.Font = Theme.F(10, System.Drawing.FontStyle.Bold);
            b.Tag = "accent";
            Theme.StyleButton(b);
            return b;
        }

        public static System.Drawing.Font Bold(System.Drawing.Font f, float size)
        {
            return Theme.F(size, System.Drawing.FontStyle.Bold);
        }
    }
}
