using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NectorPC
{
    public class Instrument
    {
        public string Id;
        public string Name;
        public string Group;
        public double Pip;       // price step counted as one pip (or point)
        public double Contract;  // units per 1.00 lot
        public double Price;     // approximate starting price, editable in the app
        public double QuoteUSD;  // value of 1 unit of the quote currency in USD

        public override string ToString() { return Id; }
    }

    public static class Markets
    {
        private static readonly Dictionary<string, double> Usd = new Dictionary<string, double>
        {
            { "USD", 1 }, { "EUR", 1.085 }, { "GBP", 1.27 }, { "JPY", 1.0 / 150 },
            { "CHF", 1.13 }, { "AUD", 0.66 }, { "CAD", 0.73 }, { "NZD", 0.60 }
        };

        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "USD", "US Dollar" }, { "EUR", "Euro" }, { "GBP", "British Pound" }, { "JPY", "Japanese Yen" },
            { "CHF", "Swiss Franc" }, { "AUD", "Australian Dollar" }, { "CAD", "Canadian Dollar" },
            { "NZD", "New Zealand Dollar" }
        };

        private static double U(string c) { double v; return Usd.TryGetValue(c, out v) ? v : 1; }
        private static string N(string c) { string v; return Names.TryGetValue(c, out v) ? v : c; }

        private static Instrument Fx(string s, string group)
        {
            string b = s.Substring(0, 3), q = s.Substring(3, 3);
            return new Instrument
            {
                Id = s, Name = N(b) + " / " + N(q), Group = group,
                Pip = q == "JPY" ? 0.01 : 0.0001, Contract = 100000,
                Price = U(b) / U(q), QuoteUSD = U(q)
            };
        }

        private static Instrument Exotic(string s, string name, double price)
        {
            return new Instrument { Id = s, Name = name, Group = "Exotic pairs", Pip = 0.0001,
                                    Contract = 100000, Price = price, QuoteUSD = 1 / price };
        }

        private static Instrument Other(string s, string name, string group, double pip, double contract, double price)
        {
            return new Instrument { Id = s, Name = name, Group = group, Pip = pip,
                                    Contract = contract, Price = price, QuoteUSD = 1 };
        }

        public static readonly string[] Groups = new string[]
        {
            "Major pairs", "Minor pairs (crosses)", "Exotic pairs", "Gold and silver", "Oil, indices, crypto"
        };

        public static readonly List<Instrument> All = Build();

        private static List<Instrument> Build()
        {
            List<Instrument> all = new List<Instrument>();
            foreach (string s in "EURUSD GBPUSD USDJPY USDCHF AUDUSD USDCAD NZDUSD".Split(' '))
                all.Add(Fx(s, "Major pairs"));
            foreach (string s in ("EURGBP EURJPY EURCHF EURAUD EURCAD EURNZD GBPJPY GBPCHF GBPAUD GBPCAD GBPNZD " +
                                  "AUDJPY AUDNZD AUDCAD AUDCHF CADJPY CADCHF CHFJPY NZDJPY NZDCAD NZDCHF").Split(' '))
                all.Add(Fx(s, "Minor pairs (crosses)"));
            all.Add(Exotic("USDZAR", "US Dollar / South African Rand", 18));
            all.Add(Exotic("USDMXN", "US Dollar / Mexican Peso", 17.5));
            all.Add(Exotic("USDTRY", "US Dollar / Turkish Lira", 35));
            all.Add(Exotic("USDSEK", "US Dollar / Swedish Krona", 10.5));
            all.Add(Exotic("USDNOK", "US Dollar / Norwegian Krone", 10.8));
            all.Add(Exotic("USDSGD", "US Dollar / Singapore Dollar", 1.34));
            all.Add(Exotic("USDPLN", "US Dollar / Polish Zloty", 4.0));
            all.Add(Exotic("USDHKD", "US Dollar / Hong Kong Dollar", 7.8));
            all.Add(Exotic("USDCNH", "US Dollar / Offshore Yuan", 7.2));
            all.Add(Other("XAUUSD", "Gold (100 oz per lot)", "Gold and silver", 0.1, 100, 4000));
            all.Add(Other("XAGUSD", "Silver (5,000 oz per lot)", "Gold and silver", 0.01, 5000, 50));
            const string g = "Oil, indices, crypto";
            all.Add(Other("USOIL", "US Crude Oil (1,000 bbl per lot)", g, 0.01, 1000, 60));
            all.Add(Other("US30", "Dow Jones 30", g, 1, 1, 47000));
            all.Add(Other("US500", "S&P 500", g, 1, 1, 6800));
            all.Add(Other("NAS100", "Nasdaq 100", g, 1, 1, 25000));
            all.Add(Other("BTCUSD", "Bitcoin", g, 1, 1, 90000));
            all.Add(Other("ETHUSD", "Ethereum", g, 1, 1, 3000));
            return all;
        }
    }

    /// <summary>The calculator formulas, identical to the iPhone app.</summary>
    public static class CalcMath
    {
        public static double Parse(string s)
        {
            double v;
            if (s == null) return 0;
            return double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        public static string Money(double v) { return "$" + v.ToString("F2", CultureInfo.InvariantCulture); }

        public static double PipValue(Instrument i, double q2usd) { return i.Pip * i.Contract * q2usd; }
        public static double Profit(double pipValue, double lots, double pips) { return pipValue * lots * pips; }

        public static double Margin(Instrument i, double lots, double price, double q2usd, double leverage)
        {
            return lots * i.Contract * price * q2usd / Math.Max(leverage, 1);
        }

        public static double RiskMoney(double balance, double riskPct) { return balance * riskPct / 100; }

        public static double SizeLots(double riskMoney, double stop, double pipValue)
        {
            double d = stop * pipValue;
            return d > 0 ? riskMoney / d : 0;
        }

        public static string Unit(Instrument i)
        {
            return i.Group == "Oil, indices, crypto" && i.Id != "USOIL" ? "points" : "pips";
        }

        public static string PriceText(Instrument i)
        {
            double p = i.Price;
            return p < 10 ? p.ToString("F4", CultureInfo.InvariantCulture)
                 : p < 1000 ? p.ToString("F2", CultureInfo.InvariantCulture)
                 : p.ToString("F0", CultureInfo.InvariantCulture);
        }

        public static string QuoteText(Instrument i) { return i.QuoteUSD.ToString("F5", CultureInfo.InvariantCulture); }
    }
}
