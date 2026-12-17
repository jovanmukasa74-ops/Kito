using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NectorPC
{
    // Shows the practice terminal INSIDE the app using Microsoft Edge WebView2.
    // The WebView2 DLLs are loaded at run time (no build-time reference), so the project still builds
    // without them; in that case this tab falls back to the "open in browser" panel.
    public class TradeTab : UserControl
    {
        private readonly Panel fallback = new Panel();
        private readonly Label status = new Label();
        private bool started;
        private readonly Button install = Ui.GreenButton("Set up the terminal (one-time download)");

        public TradeTab()
        {
            fallback.Dock = DockStyle.Fill;
            Controls.Add(fallback);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.Padding = new Padding(28, 8, 24, 24);
            fallback.Controls.Add(flow);

            Label h = new Label();
            h.Text = "Practice trading terminal";
            h.Font = Ui.Bold(Font, 16);
            h.AutoSize = true;
            flow.Controls.Add(h);

            status.Text = "Loading the terminal...";
            status.Size = new Size(700, 130);
            status.Margin = new Padding(3, 12, 3, 12);
            flow.Controls.Add(status);

            install.Click += delegate { started = false; WebView2Setup.ResetDeclined(); started = true; StartWebView(); };
            install.Visible = false;
            flow.Controls.Add(install);

            Label note = new Label();
            note.Text = "Practice account only. This is education, not financial advice.";
            note.ForeColor = SystemColors.GrayText;
            note.AutoSize = true;
            note.Margin = new Padding(3, 16, 3, 3);
            flow.Controls.Add(note);

            VisibleChanged += delegate
            {
                if (Visible && !started) { started = true; StartWebView(); }
            };
        }

        private static string TerminalPath
        {
            get { return Path.Combine(AppData.DataDir, "terminal.html"); }
        }

        private async void StartWebView()
        {
            try
            {
                status.Text = "Loading the terminal...";
                if (!await WebView2Setup.EnsureAsync(this))
                {
                    status.Text = "The terminal needs a one-time setup download. Press the button below to install it.";
                    install.Visible = true;
                    return;
                }
                install.Visible = false;
                Tuple<Control, object> r = await WebView2Setup.CreateViewAsync(this, Theme.Bg);
                Control wv = r.Item1;
                WebView2Setup.Navigate(r.Item2, new Uri(TerminalPath).AbsoluteUri);
                wv.BringToFront();
                fallback.Visible = false;
            }
            catch (Exception ex)
            {
                Exception e = ex;
                while (e.InnerException != null) e = e.InnerException;
                status.Text = "The built-in terminal could not start (" + (IntPtr.Size * 8) + "-bit):\r\n" + e.Message +
                              "\r\n\r\nPress the button to try the setup again.";
                install.Visible = true;
            }
        }

    }
}
