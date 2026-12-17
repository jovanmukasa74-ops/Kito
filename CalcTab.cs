using System;
using System.Drawing;
using System.Windows.Forms;

namespace NectorPC
{
    public class CalcTab : UserControl
    {
        private readonly ComboBox cmb = new ComboBox();
        private readonly Label nameL = new Label();
        private readonly TextBox price = new TextBox(), q2usd = new TextBox(), pips = new TextBox(),
            lots = new TextBox(), leverage = new TextBox(), balance = new TextBox(),
            riskPct = new TextBox(), stop = new TextBox();
        private readonly Label pipsL, stopL, pipValueL, pipValueOut = Out(), profitOut = Out(), marginOut = Out(),
            riskOut = Out(), lotsOut = Out();
        private bool loading;

        private static Label Out()
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Right;
            l.TextAlign = ContentAlignment.MiddleRight;
            return l;
        }

        public CalcTab()
        {
            Panel scroll = new Panel();
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            Controls.Add(scroll);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.AutoSize = true;
            flow.Padding = new Padding(0, 0, 16, 16);
            scroll.Controls.Add(flow);

            // Instrument
            TableLayoutPanel t1 = AddGroup(flow, "Instrument");
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (Instrument i in Markets.All) cmb.Items.Add(i);
            AddRow(t1, "Instrument", cmb);
            nameL.AutoSize = true;
            nameL.ForeColor = SystemColors.GrayText;
            t1.Controls.Add(nameL);
            t1.SetColumnSpan(nameL, 2);
            AddRow(t1, "Price (edit to the live price)", price);
            AddRow(t1, "1 quote unit in USD", q2usd);
            Label note = new Label();
            note.Text = "Starting prices are rough. Enter the current price and rate for accurate results. Check your broker's contract size.";
            note.ForeColor = SystemColors.GrayText;
            note.Size = new Size(470, 32);
            t1.Controls.Add(note);
            t1.SetColumnSpan(note, 2);

            // Profit or loss
            TableLayoutPanel t2 = AddGroup(flow, "Profit or loss");
            pipsL = AddRow(t2, "Move in pips", pips);
            AddRow(t2, "Lots", lots);
            pipValueL = AddRow(t2, "Value of 1 pip per lot", pipValueOut);
            AddRow(t2, "Profit or loss", profitOut);
            profitOut.Font = Ui.Bold(Font, 12);
            profitOut.ForeColor = Ui.Green;
            AddRow(t2, "Margin needed", marginOut);
            AddRow(t2, "Leverage 1:", leverage);

            // Position size
            TableLayoutPanel t3 = AddGroup(flow, "Position size from risk");
            AddRow(t3, "Account balance ($)", balance);
            AddRow(t3, "Risk per trade (%)", riskPct);
            stopL = AddRow(t3, "Stop loss in pips", stop);
            AddRow(t3, "Money at risk", riskOut);
            AddRow(t3, "Lot size", lotsOut);
            lotsOut.Font = Ui.Bold(Font, 12);
            lotsOut.ForeColor = Ui.Green;

            pips.Text = "20"; lots.Text = "0.10"; balance.Text = "10000";
            riskPct.Text = "1"; stop.Text = "20"; leverage.Text = "100";

            foreach (TextBox tb in new TextBox[] { price, q2usd, pips, lots, leverage, balance, riskPct, stop })
            {
                tb.TextAlign = HorizontalAlignment.Right;
                tb.TextChanged += delegate { Recalc(); };
            }
            cmb.SelectedIndexChanged += delegate { LoadInstrument(); };
            cmb.SelectedIndex = 0;
        }

        private static TableLayoutPanel AddGroup(FlowLayoutPanel parent, string title)
        {
            CardBox g = new CardBox();
            g.Text = title;
            g.Margin = new Padding(3, 3, 3, 14);
            g.Width = 520;
            g.AutoSize = true;
            g.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g.Padding = new Padding(14, 8, 14, 10);
            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            t.AutoSize = true;
            t.Dock = DockStyle.Fill;
            g.Controls.Add(t);
            parent.Controls.Add(g);
            return t;
        }

        private static Label AddRow(TableLayoutPanel t, string label, Control c)
        {
            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(3, 6, 3, 6);
            t.Controls.Add(l);
            if (!(c is Label)) c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            t.Controls.Add(c);
            return l;
        }

        private Instrument Ins { get { return (Instrument)cmb.SelectedItem; } }

        private void LoadInstrument()
        {
            Instrument i = Ins;
            if (i == null) return;
            loading = true;
            price.Text = CalcMath.PriceText(i);
            q2usd.Text = CalcMath.QuoteText(i);
            nameL.Text = i.Name + "  (" + i.Group + ")";
            string unit = CalcMath.Unit(i);
            string one = unit == "pips" ? "pip" : "point";
            pipsL.Text = "Move in " + unit;
            stopL.Text = "Stop loss in " + unit;
            pipValueL.Text = "Value of 1 " + one + " per lot";
            loading = false;
            Recalc();
        }

        private void Recalc()
        {
            if (loading || Ins == null) return;
            Instrument i = Ins;
            double q = CalcMath.Parse(q2usd.Text);
            double pv = CalcMath.PipValue(i, q);
            double lotsN = CalcMath.Parse(lots.Text);
            pipValueOut.Text = CalcMath.Money(pv);
            profitOut.Text = CalcMath.Money(CalcMath.Profit(pv, lotsN, CalcMath.Parse(pips.Text)));
            marginOut.Text = CalcMath.Money(CalcMath.Margin(i, lotsN, CalcMath.Parse(price.Text), q, CalcMath.Parse(leverage.Text)));
            double risk = CalcMath.RiskMoney(CalcMath.Parse(balance.Text), CalcMath.Parse(riskPct.Text));
            riskOut.Text = CalcMath.Money(risk);
            lotsOut.Text = CalcMath.SizeLots(risk, CalcMath.Parse(stop.Text), pv).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
