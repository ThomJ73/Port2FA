using System;
using System.Collections;
using System.ComponentModel;
using System.Configuration.Install;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using Port2FA.Core;

namespace Port2FA.Service
{
    public class Port2FAService : ServiceBase
    {
        public const string Name = "Port2FAService";
        private ServiceHost _host;
        private ConfigStore _store;

        public Port2FAService()
        {
            ServiceName = Name;
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = false;
        }

        protected override void OnStart(string[] args)
        {
            ILog log = new EventLogLog();
            try
            {
                _store = new ConfigStore();
                _host = new ServiceHost(_store, new WindowsFirewall(), log);
                _host.Start();
            }
            catch (Exception ex)
            {
                log.Error("Start fehlgeschlagen: " + ex);
                ExitCode = 1064;
                Stop();
            }
        }

        protected override void OnStop() => _host?.Stop();
    }

    [RunInstaller(true)]
    public class Port2FAInstaller : Installer
    {
        public Port2FAInstaller()
        {
            var pi = new ServiceProcessInstaller { Account = ServiceAccount.LocalSystem };
            var si = new ServiceInstaller
            {
                ServiceName = Port2FAService.Name,
                DisplayName = "Port2FA Torwächter",
                Description = "Schaltet Ports per Windows-Firewall nur für Clients frei, die sich mit einem authentifizierten Klopf-Paket (UDP) angemeldet haben.",
                StartType = ServiceStartMode.Automatic
            };
            Installers.Add(si);
            Installers.Add(pi);
        }

        public override void Install(IDictionary stateSaver)
        {
            base.Install(stateSaver);
            EventLogLog.EnsureSource();
        }
    }

    internal static class Program
    {
        private const string Usage =
            "Port2FA Dienst\r\n" +
            "  Port2FAService.exe /install       Dienst installieren (Administrator) und starten\r\n" +
            "  Port2FAService.exe /uninstall     Dienst entfernen (Firewall-Regeln !Port2FA_* bleiben, siehe /removerules)\r\n" +
            "  Port2FAService.exe /removerules   Alle Firewall-Regeln !Port2FA_* löschen\r\n" +
            "  Port2FAService.exe /console [/datadir <Ordner>] [/nofirewall]\r\n" +
            "                                    im Vordergrund ausführen (Strg+C beendet); /nofirewall = Trockenlauf";

        public static int Main(string[] args)
        {
            if (!Environment.UserInteractive && args.Length == 0)
            {
                ServiceBase.Run(new ServiceBase[] { new Port2FAService() });
                return 0;
            }
            if (args.Length == 0)
            {
                Console.WriteLine(Usage);
                return 2;
            }
            try
            {
                string a0 = args[0].ToLowerInvariant();
                if ((a0 == "/install" || a0 == "-install" || a0 == "/uninstall" || a0 == "-uninstall" || a0 == "/removerules" || a0 == "-removerules") && !IsAdmin())
                {
                    Console.WriteLine("Bitte als Administrator ausführen.");
                    return 5;
                }
                switch (a0)
                {
                    case "/install":
                    case "-install":
                        return DoInstall();
                    case "/uninstall":
                    case "-uninstall":
                        return DoUninstall();
                    case "/removerules":
                    case "-removerules":
                        var fwr = new WindowsFirewall();
                        foreach (var n in fwr.ListManagedRuleNames())
                        {
                            fwr.RemoveRule(n);
                            Console.WriteLine("Entfernt: " + n);
                        }
                        return 0;
                    case "/console":
                    case "-console":
                        return RunConsole(args);
                    default:
                        Console.WriteLine(Usage);
                        return 2;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Fehler: " + ex.Message);
                return 1;
            }
        }

        private static bool IsAdmin()
        {
            using (var id = WindowsIdentity.GetCurrent())
            {
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        private static int DoInstall()
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            ConfigStore.SecureDirectory(ConfigStore.DefaultDirectory());
            ManagedInstallerClass.InstallHelper(new[] { exe });
            RunSc("failure " + Port2FAService.Name + " reset= 86400 actions= restart/5000/restart/5000/restart/30000");
            RunSc("start " + Port2FAService.Name);
            Console.WriteLine("Installiert und gestartet. Verwaltung: Port2FAManager.exe");
            return 0;
        }

        private static int DoUninstall()
        {
            RunSc("stop " + Port2FAService.Name);
            Thread.Sleep(1500);
            ManagedInstallerClass.InstallHelper(new[] { "/u", Assembly.GetExecutingAssembly().Location });
            Console.WriteLine("Dienst entfernt. Die Firewall-Regeln !Port2FA_* bestehen weiter; mit /removerules entfernen.");
            return 0;
        }

        private static void RunSc(string arguments)
        {
            using (var p = Process.Start(new ProcessStartInfo("sc.exe", arguments) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
            {
                p.StandardOutput.ReadToEnd();
                p.WaitForExit();
            }
        }

        private static int RunConsole(string[] args)
        {
            string dataDir = null;
            bool noFw = false;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "/datadir": dataDir = args[++i]; break;
                    case "/nofirewall": noFw = true; break;
                }
            }
            ILog log = new ConsoleLog();
            var store = new ConfigStore(dataDir, dataDir == null);
            IFirewallApplier fw = noFw ? (IFirewallApplier)new TraceFirewall(log) : new WindowsFirewall();
            var host = new ServiceHost(store, fw, log);
            host.Start();
            Console.WriteLine("Läuft. Strg+C beendet.");
            var done = new ManualResetEvent(false);
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; done.Set(); };
            done.WaitOne();
            host.Stop();
            return 0;
        }
    }
}
