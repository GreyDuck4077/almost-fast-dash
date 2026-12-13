using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace AlmostFastDash.CommandLine
{
    /// <summary>
    /// --startup-check: tries Startup's steps on ping.exe, a harmless Windows program that waits while it pings:
    /// opening an app and closing only that one, closing a listed program and remembering it to open again, and
    /// refusing to close a protected one. Prints PASS or FAIL for each; exit code 1 when any fails.
    /// </summary>
    internal static class StartupCheck
    {
        public static int Run()
        {
            string ping = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), "PING.EXE");
            int failed = 0;
            void Check(string name, bool ok, string detail = "")
            {
                Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
                if (!ok) failed++;
            }
            int Running() => Process.GetProcessesByName("PING").Length;
            int before = Running();

            // Open: started once, not again while it's running, and closed by Put back.
            string result = AppLauncher.Launch(new LaunchApp { Path = ping, Arguments = "-n 60 127.0.0.1", Minimized = true });
            Thread.Sleep(500);
            Check("opens the app", result.EndsWith("started") && Running() == before + 1, result);
            string again = AppLauncher.Launch(new LaunchApp { Path = ping, Arguments = "-n 60 127.0.0.1", Minimized = true });
            Check("leaves an app that's already open", again.EndsWith("already running"), again);
            int closed = AppLauncher.CloseStarted();
            Thread.Sleep(300);
            Check("closes only what it opened", closed == 1 && Running() == before, closed + " closed");

            // Close a listed program; it's remembered to open again.
            using (Process.Start(new ProcessStartInfo(ping, "-n 60 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }))
            {
                Thread.Sleep(300);
                List<string> gone = AppCloser.CloseListed(new[] { new CloseApp { Path = "PING.exe" } });
                Thread.Sleep(300);
                Check("closes a listed program", gone.Contains("PING") && Running() == before, string.Join(",", gone));
            }
            string closedFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher.closed");
            Check("remembers it to open again", File.Exists(closedFile) &&
                File.ReadAllText(closedFile).IndexOf("PING.EXE", StringComparison.OrdinalIgnoreCase) >= 0);
            try { File.Delete(closedFile); } catch (IOException) { }

            // Never closed: Windows' own and iRacing's.
            List<string> refused = AppCloser.CloseListed(new[] { new CloseApp { Path = "explorer.exe", Force = true },
                new CloseApp { Path = "iRacingSim64DX11.exe", Force = true } });
            Check("never closes Windows or iRacing", refused.Count == 0);
            Console.WriteLine(failed == 0 ? "ALL STARTUP CHECKS PASSED" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }
    }
}
