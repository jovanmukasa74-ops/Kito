using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NectorPC
{
    // Finds, downloads (one time) and creates the Edge WebView2 control used for the terminal and the illustrated lessons.
    // Everything is loaded at run time, so the project still builds without the DLLs.
    public static class WebView2Setup
    {
        private static Task<bool> pending;
        private static bool declined;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool DeleteFile(string path);

        // Removes the "downloaded from the internet" mark (Zone.Identifier) so .NET will load the DLLs.
        private static void Unblock(string dir)
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir, "*.dll", SearchOption.AllDirectories))
                    DeleteFile(f + ":Zone.Identifier");
            }
            catch (Exception) { }
        }

        public static string LocalDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector", "wv2"); }
        }

        public static string FindDir()
        {
            string[] dirs = { AppDomain.CurrentDomain.BaseDirectory, LocalDir };
            foreach (string d in dirs)
                if (File.Exists(Path.Combine(d, "Microsoft.Web.WebView2.Core.dll")) &&
                    File.Exists(Path.Combine(d, "Microsoft.Web.WebView2.WinForms.dll"))) return d;
            return null;
        }

        // Makes sure the components exist. Asks once per session before downloading (about 10 MB, one time only).
        public static Task<bool> EnsureAsync(IWin32Window owner)
        {
            if (FindDir() != null) return Task.FromResult(true);
            if (declined) return Task.FromResult(false);
            if (pending == null || pending.IsCompleted) pending = AskAndInstall(owner);
            return pending;
        }

        private static async Task<bool> AskAndInstall(IWin32Window owner)
        {
            DialogResult r = MessageBox.Show(owner,
                "The built-in terminal and the illustrated lessons need a small one-time download (about 10 MB, from Microsoft's NuGet site).\r\n\r\nDownload and install it now?",
                "Nector - one-time setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) { declined = true; return false; }
            return await InstallComponentsAsync(owner);
        }

        public static void ResetDeclined() { declined = false; }

        public static async Task<bool> InstallComponentsAsync(IWin32Window owner)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "nector_wv2_" + Guid.NewGuid().ToString("N"));
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | ServicePointManager.SecurityProtocol;
                Directory.CreateDirectory(tmp);
                string zip = Path.Combine(tmp, "pkg.zip");
                using (WebClient wc = new WebClient())
                    await wc.DownloadFileTaskAsync("https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2", zip);
                string x = Path.Combine(tmp, "x");
                await Task.Run(() => ZipFile.ExtractToDirectory(zip, x));

                string managed = Path.Combine(x, "lib", "net462");
                if (!Directory.Exists(managed))
                    managed = Directory.GetDirectories(Path.Combine(x, "lib"), "net4*").OrderByDescending(d => d).First();
                Directory.CreateDirectory(Path.Combine(LocalDir, "x64"));
                Directory.CreateDirectory(Path.Combine(LocalDir, "x86"));
                File.Copy(Path.Combine(managed, "Microsoft.Web.WebView2.Core.dll"), Path.Combine(LocalDir, "Microsoft.Web.WebView2.Core.dll"), true);
                File.Copy(Path.Combine(managed, "Microsoft.Web.WebView2.WinForms.dll"), Path.Combine(LocalDir, "Microsoft.Web.WebView2.WinForms.dll"), true);
                File.Copy(Path.Combine(x, "runtimes", "win-x64", "native", "WebView2Loader.dll"), Path.Combine(LocalDir, "x64", "WebView2Loader.dll"), true);
                File.Copy(Path.Combine(x, "runtimes", "win-x86", "native", "WebView2Loader.dll"), Path.Combine(LocalDir, "x86", "WebView2Loader.dll"), true);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "The download did not work (" + ex.Message + ").\r\n\r\nCheck your internet connection and open this tab again to retry.",
                    "Nector", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                declined = false;
                return false;
            }
            finally
            {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception) { }
            }
        }

        // Installs Microsoft's Edge WebView2 Runtime (only needed on PCs that do not have it).
        private static async Task<bool> InstallRuntimeAsync(IWin32Window owner)
        {
            string exe = Path.Combine(Path.GetTempPath(), "MicrosoftEdgeWebview2Setup.exe");
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | ServicePointManager.SecurityProtocol;
                using (WebClient wc = new WebClient())
                    await wc.DownloadFileTaskAsync("https://go.microsoft.com/fwlink/p/?LinkId=2124703", exe);
                ProcessStartInfo psi = new ProcessStartInfo(exe, "/silent /install");
                psi.UseShellExecute = true;
                Process p = Process.Start(psi);
                await Task.Run(() => p.WaitForExit());
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "Could not install the Edge WebView2 Runtime: " + ex.Message, "Nector", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        private static bool IsRuntimeMissing(Exception e)
        {
            string n = e.GetType().Name;
            return n.IndexOf("RuntimeNotFound", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   e.Message.IndexOf("WebView2 Runtime", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   e.Message.IndexOf("0x80070002", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Creates a WebView2 control (not yet added to a parent). Returns the control and its CoreWebView2 object.
        public static Task<Tuple<Control, object>> CreateViewAsync(Control parent, Color back)
        {
            return CreateViewAsync(parent, back, "");
        }

        // profile = "" uses the shared folder; "olymp" / "mt5" give each trading site its own saved login.
        public static async Task<Tuple<Control, object>> CreateViewAsync(Control parent, Color back, string profile)
        {
            Exception failure = null;
            try { return await CreateCore(parent, back, profile); }
            catch (Exception ex) { failure = ex; }

            // C# 5 does not allow await inside a catch block, so the recovery happens here, after it.
            Exception e = failure;
            while (e.InnerException != null) e = e.InnerException;
            if (!IsRuntimeMissing(e)) throw new Exception(e.Message, failure);
            DialogResult r = MessageBox.Show(parent,
                "Microsoft Edge WebView2 Runtime is not installed on this PC. Install it now (a small download from Microsoft)?",
                "Nector - one-time setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) throw new Exception(e.Message, failure);
            if (!await InstallRuntimeAsync(parent)) throw new Exception(e.Message, failure);
            return await CreateCore(parent, back, profile);
        }

        private static async Task<Tuple<Control, object>> CreateCore(Control parent, Color back, string profile)
        {
            string dir = FindDir();
            if (dir == null) throw new Exception("The WebView2 components are not installed.");
            string bits = IntPtr.Size == 8 ? "x64" : "x86";
            string loader = Path.Combine(dir, bits, "WebView2Loader.dll");
            if (!File.Exists(loader)) loader = Path.Combine(dir, "WebView2Loader.dll");
            if (!File.Exists(loader)) throw new Exception("WebView2Loader.dll (" + bits + ") is missing.");
            if (LoadLibrary(loader) == IntPtr.Zero)
                throw new Exception("Could not load " + loader + " (Windows error " + Marshal.GetLastWin32Error() + ").");

            Unblock(dir);
            Assembly core = Assembly.LoadFrom(Path.Combine(dir, "Microsoft.Web.WebView2.Core.dll"));
            Assembly win = Assembly.LoadFrom(Path.Combine(dir, "Microsoft.Web.WebView2.WinForms.dll"));
            string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector", profile.Length == 0 ? "WebView2" : "WebView2_" + profile);
            Directory.CreateDirectory(userData);

            Type envType = core.GetType("Microsoft.Web.WebView2.Core.CoreWebView2Environment", true);
            MethodInfo create = envType.GetMethods().First(m => m.Name == "CreateAsync" && m.GetParameters().Length == 3);
            Task envTask = (Task)create.Invoke(null, new object[] { null, userData, null });
            await envTask;
            object env = envTask.GetType().GetProperty("Result").GetValue(envTask, null);

            Type wvType = win.GetType("Microsoft.Web.WebView2.WinForms.WebView2", true);
            Control wv = (Control)Activator.CreateInstance(wvType);
            wv.Dock = DockStyle.Fill;
            PropertyInfo bgp = wvType.GetProperty("DefaultBackgroundColor");
            if (bgp != null) { try { bgp.SetValue(wv, back, null); } catch (Exception) { } }
            parent.Controls.Add(wv);
            wv.BringToFront();
            IntPtr handle = wv.Handle;   // forces the window to exist, so a hidden page can load too
            MethodInfo ensure = wvType.GetMethod("EnsureCoreWebView2Async", new Type[] { envType });
            Task init = (Task)ensure.Invoke(wv, new object[] { env });
            await init;
            object coreWv = wvType.GetProperty("CoreWebView2").GetValue(wv, null);
            return Tuple.Create(wv, coreWv);
        }

        // Runs JavaScript in the page and returns its result as text (JSON), or null if it failed.
        public static async Task<string> RunScriptAsync(object coreWv, string js)
        {
            try
            {
                MethodInfo m = coreWv.GetType().GetMethod("ExecuteScriptAsync", new Type[] { typeof(string) });
                Task t = (Task)m.Invoke(coreWv, new object[] { js });
                await t;
                return (string)t.GetType().GetProperty("Result").GetValue(t, null);
            }
            catch (Exception) { return null; }
        }

        public static void Navigate(object coreWv, string url)
        {
            MethodInfo nav = coreWv.GetType().GetMethod("Navigate", new Type[] { typeof(string) });
            nav.Invoke(coreWv, new object[] { url });
        }
    }
}
