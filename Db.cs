using System;
using System.Collections.Generic;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;

namespace NectorPC
{
    public class AppException : Exception
    {
        public AppException(string message) : base(message) { }
    }

    public class Account
    {
        public int Id;
        public string Name;
        public string Email;
    }

    public class TradeRow
    {
        public int Id;
        public DateTime At;
        public string Source;
        public string Direction;
        public string Result;      // null = not marked yet, otherwise "Won" or "Lost"
    }

    /// <summary>All MySQL access. Passwords are salted and hashed (PBKDF2); the database never sees the plain password.</summary>
    public static class Db
    {
        private static readonly Regex EmailRx = new Regex(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$");
        private static int failures;
        private static DateTime blockedUntil = DateTime.MinValue;

        private static MySqlConnection Open()
        {
            string cs = ConfigurationManager.ConnectionStrings["Nector"].ConnectionString;
            MySqlConnection c = new MySqlConnection(cs);
            c.Open();
            return c;
        }

        public static void Check()
        {
            using (MySqlConnection c = Open()) { }
        }

        public static string Describe(Exception ex)
        {
            if (ex is AppException) return ex.Message;
            if (ex is MySqlException)
                return "Cannot use the MySQL database. Make sure the MySQL service is running and that sql\\nector.sql " +
                       "was loaded, and check the connection string in Nector.exe.config.\r\n\r\n" + ex.Message;
            return ex.Message;
        }

        // ---------- password hashing ----------
        private static string ToHex(byte[] b)
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        private static byte[] FromHex(string s)
        {
            byte[] b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16);
            return b;
        }

        private static string NewSalt()
        {
            byte[] b = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(b);
            return ToHex(b);
        }

        private static string Hash(string password, string saltHex)
        {
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, FromHex(saltHex), 20000))
                return ToHex(kdf.GetBytes(32));
        }

        private static bool SameText(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        // ---------- accounts ----------
        public static Account SignUp(string name, string email, string password, string confirm)
        {
            name = (name ?? "").Trim();
            email = (email ?? "").Trim().ToLowerInvariant();
            if (name.Length == 0) throw new AppException("Enter your name.");
            if (!EmailRx.IsMatch(email)) throw new AppException("Enter a valid email address.");
            if (password == null || password.Length < 8) throw new AppException("Password must be at least 8 characters.");
            if (password != confirm) throw new AppException("Passwords do not match.");

            string salt = NewSalt();
            string hash = Hash(password, salt);
            try
            {
                using (MySqlConnection c = Open())
                {
                    using (MySqlCommand chk = new MySqlCommand("SELECT COUNT(*) FROM users WHERE email = @e", c))
                    {
                        chk.Parameters.AddWithValue("@e", email);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                            throw new AppException("An account with this email already exists.");
                    }
                    using (MySqlCommand ins = new MySqlCommand(
                        "INSERT INTO users (name, email, salt, pass_hash, best_score, created_at) " +
                        "VALUES (@n, @e, @s, @h, 0, NOW())", c))
                    {
                        ins.Parameters.AddWithValue("@n", name);
                        ins.Parameters.AddWithValue("@e", email);
                        ins.Parameters.AddWithValue("@s", salt);
                        ins.Parameters.AddWithValue("@h", hash);
                        ins.ExecuteNonQuery();
                        return new Account { Id = (int)ins.LastInsertedId, Name = name, Email = email };
                    }
                }
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062) throw new AppException("An account with this email already exists.");
                throw;
            }
        }

        public static Account LogIn(string email, string password)
        {
            if (DateTime.Now < blockedUntil)
                throw new AppException("Too many attempts. Try again in " +
                    ((int)(blockedUntil - DateTime.Now).TotalSeconds + 1) + " seconds.");

            email = (email ?? "").Trim().ToLowerInvariant();
            Account found = null;
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT id, name, email, salt, pass_hash FROM users WHERE email = @e", c))
            {
                cmd.Parameters.AddWithValue("@e", email);
                using (MySqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        string salt = r.GetString(3), stored = r.GetString(4);
                        if (SameText(Hash(password ?? "", salt), stored))
                            found = new Account { Id = r.GetInt32(0), Name = r.GetString(1), Email = r.GetString(2) };
                    }
                }
            }
            if (found == null)
            {
                failures++;
                if (failures >= 5) { blockedUntil = DateTime.Now.AddSeconds(30); failures = 0; }
                throw new AppException("Wrong email or password.");
            }
            failures = 0;
            return found;
        }

        public static string StoredHash(int userId)
        {
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand("SELECT pass_hash FROM users WHERE id = @u", c))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                return Convert.ToString(cmd.ExecuteScalar());
            }
        }

        public static Account Resume(string email, string hash)
        {
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT id, name, email FROM users WHERE email = @e AND pass_hash = @h", c))
            {
                cmd.Parameters.AddWithValue("@e", email);
                cmd.Parameters.AddWithValue("@h", hash);
                using (MySqlDataReader r = cmd.ExecuteReader())
                    return r.Read() ? new Account { Id = r.GetInt32(0), Name = r.GetString(1), Email = r.GetString(2) } : null;
            }
        }

        public static void DeleteAccount(int userId)
        {
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand("DELETE FROM users WHERE id = @u", c)) // progress rows cascade
            {
                cmd.Parameters.AddWithValue("@u", userId);
                cmd.ExecuteNonQuery();
            }
        }

        // ---------- progress ----------
        public static HashSet<int> LoadDone(int userId)
        {
            HashSet<int> set = new HashSet<int>();
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand("SELECT lesson_id FROM lessons_done WHERE user_id = @u", c))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                using (MySqlDataReader r = cmd.ExecuteReader()) { while (r.Read()) set.Add(r.GetInt32(0)); }
            }
            return set;
        }

        public static void SetDone(int userId, int lessonId, bool on)
        {
            string sql = on ? "INSERT IGNORE INTO lessons_done (user_id, lesson_id) VALUES (@u, @k)"
                            : "DELETE FROM lessons_done WHERE user_id = @u AND lesson_id = @k";
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                cmd.Parameters.AddWithValue("@k", lessonId);
                cmd.ExecuteNonQuery();
            }
        }

        public static HashSet<string> LoadChecks(int userId)
        {
            HashSet<string> set = new HashSet<string>();
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand("SELECT check_key FROM practical_checks WHERE user_id = @u", c))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                using (MySqlDataReader r = cmd.ExecuteReader()) { while (r.Read()) set.Add(r.GetString(0)); }
            }
            return set;
        }

        public static void SetCheck(int userId, string key, bool on)
        {
            string sql = on ? "INSERT IGNORE INTO practical_checks (user_id, check_key) VALUES (@u, @k)"
                            : "DELETE FROM practical_checks WHERE user_id = @u AND check_key = @k";
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                cmd.Parameters.AddWithValue("@k", key);
                cmd.ExecuteNonQuery();
            }
        }

        public static int GetBest(int userId)
        {
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand("SELECT best_score FROM users WHERE id = @u", c))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                object o = cmd.ExecuteScalar();
                return o == null ? 0 : Convert.ToInt32(o);
            }
        }

        public static void SetBest(int userId, int pct)
        {
            using (MySqlConnection c = Open())
            using (MySqlCommand cmd = new MySqlCommand(
                "UPDATE users SET best_score = GREATEST(best_score, @b) WHERE id = @u", c))
            {
                cmd.Parameters.AddWithValue("@b", pct);
                cmd.Parameters.AddWithValue("@u", userId);
                cmd.ExecuteNonQuery();
            }
        }
        // ---------- trade history (kept in MySQL, so every copy of Nector using this database shows the same results) ----------
        private static Exception TradesError(MySqlException ex)
        {
            if (ex.Number == 1146)
                return new AppException("The trade history table is missing. Run sql\\nector.sql again " +
                                        "(it is safe to repeat), then restart Nector.");
            return ex;
        }

        public static int AddTrade(int userId, string source, string direction)
        {
            try
            {
                using (MySqlConnection c = Open())
                using (MySqlCommand cmd = new MySqlCommand(
                    "INSERT INTO trades (user_id, created_at, source, direction) VALUES (@u, NOW(), @s, @d)", c))
                {
                    cmd.Parameters.AddWithValue("@u", userId);
                    cmd.Parameters.AddWithValue("@s", source);
                    cmd.Parameters.AddWithValue("@d", direction);
                    cmd.ExecuteNonQuery();
                    return (int)cmd.LastInsertedId;
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
        }

        // Marks the newest trade that has no result yet. Returns false when there is none.
        public static bool MarkLatest(int userId, string outcome)
        {
            try
            {
                using (MySqlConnection c = Open())
                {
                    object id;
                    using (MySqlCommand find = new MySqlCommand(
                        "SELECT id FROM trades WHERE user_id = @u AND result IS NULL ORDER BY id DESC LIMIT 1", c))
                    {
                        find.Parameters.AddWithValue("@u", userId);
                        id = find.ExecuteScalar();
                    }
                    if (id == null) return false;
                    using (MySqlCommand upd = new MySqlCommand("UPDATE trades SET result = @r WHERE id = @i AND user_id = @u", c))
                    {
                        upd.Parameters.AddWithValue("@r", outcome);
                        upd.Parameters.AddWithValue("@i", Convert.ToInt32(id));
                        upd.Parameters.AddWithValue("@u", userId);
                        return upd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
        }

        // outcome null clears the result again.
        public static void SetTradeResult(int userId, int tradeId, string outcome)
        {
            try
            {
                using (MySqlConnection c = Open())
                using (MySqlCommand cmd = new MySqlCommand("UPDATE trades SET result = @r WHERE id = @i AND user_id = @u", c))
                {
                    cmd.Parameters.AddWithValue("@r", outcome == null ? (object)DBNull.Value : outcome);
                    cmd.Parameters.AddWithValue("@i", tradeId);
                    cmd.Parameters.AddWithValue("@u", userId);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
        }

        public static void DeleteTrade(int userId, int tradeId)
        {
            try
            {
                using (MySqlConnection c = Open())
                using (MySqlCommand cmd = new MySqlCommand("DELETE FROM trades WHERE id = @i AND user_id = @u", c))
                {
                    cmd.Parameters.AddWithValue("@i", tradeId);
                    cmd.Parameters.AddWithValue("@u", userId);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
        }

        public static List<TradeRow> LoadTrades(int userId, int limit)
        {
            List<TradeRow> list = new List<TradeRow>();
            try
            {
                using (MySqlConnection c = Open())
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT id, created_at, source, direction, result FROM trades WHERE user_id = @u ORDER BY id DESC LIMIT " + limit, c))
                {
                    cmd.Parameters.AddWithValue("@u", userId);
                    using (MySqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            TradeRow t = new TradeRow();
                            t.Id = r.GetInt32(0);
                            t.At = r.GetDateTime(1);
                            t.Source = r.GetString(2);
                            t.Direction = r.GetString(3);
                            t.Result = r.IsDBNull(4) ? null : r.GetString(4);
                            list.Add(t);
                        }
                    }
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
            return list;
        }

        public static void TradeCounts(int userId, out int won, out int lost, out int open)
        {
            won = 0; lost = 0; open = 0;
            try
            {
                using (MySqlConnection c = Open())
                using (MySqlCommand cmd = new MySqlCommand(
                    "SELECT result, COUNT(*) FROM trades WHERE user_id = @u GROUP BY result", c))
                {
                    cmd.Parameters.AddWithValue("@u", userId);
                    using (MySqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int n = Convert.ToInt32(r.GetValue(1));
                            if (r.IsDBNull(0)) open += n;
                            else if (r.GetString(0) == "Won") won += n;
                            else if (r.GetString(0) == "Lost") lost += n;
                        }
                    }
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
        }

        // One-time copy of the old signals.csv (time,source,direction,result) into the database.
        // Does nothing when this account already has trades. Returns how many rows were copied.
        public static int ImportCsv(int userId, string path)
        {
            if (!System.IO.File.Exists(path)) return 0;
            try
            {
                using (MySqlConnection c = Open())
                {
                    using (MySqlCommand chk = new MySqlCommand("SELECT COUNT(*) FROM trades WHERE user_id = @u", c))
                    {
                        chk.Parameters.AddWithValue("@u", userId);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0) return 0;
                    }
                    int copied = 0;
                    foreach (string line in System.IO.File.ReadAllLines(path))
                    {
                        string[] p = line.Split(',');
                        DateTime at;
                        if (p.Length < 3 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss",
                            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out at)) continue;
                        string res = p.Length > 3 ? p[3].Trim() : "";
                        using (MySqlCommand ins = new MySqlCommand(
                            "INSERT INTO trades (user_id, created_at, source, direction, result) VALUES (@u, @t, @s, @d, @r)", c))
                        {
                            ins.Parameters.AddWithValue("@u", userId);
                            ins.Parameters.AddWithValue("@t", at);
                            ins.Parameters.AddWithValue("@s", p[1]);
                            ins.Parameters.AddWithValue("@d", p[2]);
                            ins.Parameters.AddWithValue("@r", res == "Won" || res == "Lost" ? (object)res : DBNull.Value);
                            ins.ExecuteNonQuery();
                            copied++;
                        }
                    }
                    System.IO.File.Move(path, path + ".imported");
                    return copied;
                }
            }
            catch (MySqlException ex) { throw TradesError(ex); }
        }
    }
}
