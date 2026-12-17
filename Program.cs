using System;
using System.Windows.Forms;

namespace NectorPC
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try { AppData.LoadAll(); }
            catch (Exception ex)
            {
                MessageBox.Show("Could not read the lesson files in the Data folder.\r\n\r\n" + ex.Message, "Nector");
                return;
            }

            while (true)
            {
                Account account = Remember.Load();
                if (account == null)
                    using (LoginForm f = new LoginForm())
                    {
                        if (f.ShowDialog() != DialogResult.OK) return;
                        account = f.Result;
                    }

                Session session;
                try { session = new Session(account); }
                catch (Exception ex)
                {
                    Remember.Clear();
                    MessageBox.Show(Db.Describe(ex), "Nector");
                    continue;
                }

                MainForm main = new MainForm(session);
                Application.Run(main);
                if (!main.LoggedOut) return;
                Remember.Clear();
            }
        }
    }
}
