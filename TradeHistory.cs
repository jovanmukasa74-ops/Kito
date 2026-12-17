using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NectorPC
{
    /// <summary>Trade history from the MySQL database. Refreshes itself, so results marked on another copy show up here too.</summary>
    public class TradeHistoryForm : Form
    {
        private readonly Session s;
        private readonly DataGridView grid = new DataGridView();
        private readonly Label summary = new Label();
        private readonly System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer();
        private string lastSignature = null;

        public TradeHistoryForm(Session session)
        {
            s = session;
            Text = "Trade history";
            Size = new Size(760, 540);
            MinimumSize = new Size(560, 360);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Fg;
            Font = Theme.F(10);

            summary.Dock = DockStyle.Top;
            summary.Height = 56;
            summary.Padding = new Padding(14, 8, 14, 0);
            summary.ForeColor = Theme.Fg;
            summary.Font = Theme.F(11, FontStyle.Bold);

            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Theme.Bg;
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = Theme.Line;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Panel2;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Panel2;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.DefaultCellStyle.BackColor = Theme.Panel;
            grid.DefaultCellStyle.ForeColor = Theme.Fg;
            grid.DefaultCellStyle.SelectionBackColor = Theme.Hover;
            grid.DefaultCellStyle.SelectionForeColor = Theme.Fg;
            grid.RowHeadersVisible = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add("time", "Time");
            grid.Columns.Add("source", "Pair / source");
            grid.Columns.Add("dir", "Direction");
            grid.Columns.Add("result", "Result");
            grid.Columns[0].FillWeight = 140;
            grid.Columns[1].FillWeight = 120;
            grid.Columns[2].FillWeight = 80;
            grid.Columns[3].FillWeight = 80;

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Bottom;
            bar.Height = 52;
            bar.Padding = new Padding(10, 8, 10, 8);
            bar.BackColor = Theme.Bg;
            bar.Controls.Add(Btn("Mark Won", Theme.Accent, delegate { SetResult("Won"); }));
            bar.Controls.Add(Btn("Mark Lost", Theme.Danger, delegate { SetResult("Lost"); }));
            bar.Controls.Add(Btn("Clear result", Theme.Fg, delegate { SetResult(null); }));
            bar.Controls.Add(Btn("Delete", Theme.Fg, delegate { DeleteSelected(); }));
            bar.Controls.Add(Btn("Refresh", Theme.Fg, delegate { Reload(true); }));

            Controls.Add(grid);      // Fill first ...
            Controls.Add(bar);       // ... then Bottom ...
            Controls.Add(summary);   // ... then Top

            refresh.Interval = 5000;
            refresh.Tick += delegate { Reload(false); };
            Load += delegate { Reload(true); refresh.Start(); };
            FormClosed += delegate { refresh.Stop(); refresh.Dispose(); };
        }

        private static Button Btn(string text, Color color, EventHandler click)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Padding = new Padding(8, 2, 8, 2);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Theme.Panel2;
            b.ForeColor = color;
            b.FlatAppearance.BorderColor = Theme.Line;
            b.Click += click;
            return b;
        }

        private TradeRow Selected()
        {
            return grid.CurrentRow == null ? null : grid.CurrentRow.Tag as TradeRow;
        }

        private void SetResult(string outcome)
        {
            TradeRow t = Selected();
            if (t == null) return;
            Ui.Safe(this, delegate { Db.SetTradeResult(s.User.Id, t.Id, outcome); });
            Reload(true);
        }

        private void DeleteSelected()
        {
            TradeRow t = Selected();
            if (t == null) return;
            if (MessageBox.Show(this, "Delete this trade from the history?", "Nector",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Ui.Safe(this, delegate { Db.DeleteTrade(s.User.Id, t.Id); });
            Reload(true);
        }

        private void Reload(bool force)
        {
            List<TradeRow> rows;
            int won, lost, open;
            try
            {
                rows = Db.LoadTrades(s.User.Id, 500);
                Db.TradeCounts(s.User.Id, out won, out lost, out open);
            }
            catch (Exception ex)
            {
                summary.ForeColor = Theme.Danger;
                summary.Text = Db.Describe(ex);
                return;
            }

            summary.ForeColor = Theme.Fg;
            string rate = won + lost == 0 ? "-" : (100.0 * won / (won + lost)).ToString("F1") + "%";
            summary.Text = won + " won   " + lost + " lost   " + rate + " wins   " + open + " not marked\r\n" +
                           "At an 85% payout you need more than 54.1% to break even.";

            System.Text.StringBuilder sig = new System.Text.StringBuilder();
            foreach (TradeRow t in rows) sig.Append(t.Id).Append(':').Append(t.Result).Append(';');
            if (!force && sig.ToString() == lastSignature) return;
            lastSignature = sig.ToString();

            TradeRow keep = Selected();
            grid.Rows.Clear();
            foreach (TradeRow t in rows)
            {
                int i = grid.Rows.Add(t.At.ToString("yyyy-MM-dd HH:mm:ss"), t.Source, t.Direction, t.Result ?? "not marked");
                DataGridViewRow row = grid.Rows[i];
                row.Tag = t;
                row.Cells[2].Style.ForeColor = t.Direction == "BUY" ? Theme.Accent : Theme.Danger;
                row.Cells[3].Style.ForeColor = t.Result == "Won" ? Theme.Accent : t.Result == "Lost" ? Theme.Danger : Theme.Muted;
                if (keep != null && keep.Id == t.Id) { grid.CurrentCell = row.Cells[0]; }
            }
        }
    }
}
