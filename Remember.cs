using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace NectorPC
{
    // "Remember me": keeps the email and the stored password hash (never the password itself),
    // encrypted by Windows for the current Windows user.
    public static class Remember
    {
        private static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector", "remember.dat"); }
        }

        public static void Save(Account a)
        {
            try
            {
                byte[] plain = Encoding.UTF8.GetBytes(a.Email + "\n" + Db.StoredHash(a.Id));
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllBytes(FilePath, ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser));
            }
            catch (Exception) { }   // signing in still works, it just is not remembered
        }

        public static Account Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                byte[] plain = ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser);
                string[] p = Encoding.UTF8.GetString(plain).Split('\n');
                return Db.Resume(p[0], p[1]);
            }
            catch (Exception) { return null; }   // show the sign-in window, which reports any database problem
        }

        public static void Clear()
        {
            try { File.Delete(FilePath); }
            catch (Exception) { }
        }
    }
}
