using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Port2FA.Core;

namespace Port2FA.Client
{
    /// <summary>Kommandozeilenmodi ohne GUI: /knock, /list, /?</summary>
    internal static class CliMode
    {
        public static bool IsCliCommand(string arg)
        {
            switch (Normalize(arg))
            {
                case "knock":
                case "list":
                case "?":
                case "help":
                case "h":
                    return true;
                default:
                    return false;
            }
        }

        private static string Normalize(string arg)
        {
            string s = (arg ?? "").Trim();
            while (s.StartsWith("/", StringComparison.Ordinal) || s.StartsWith("-", StringComparison.Ordinal))
            {
                s = s.Substring(1);
            }
            return s.ToLowerInvariant();
        }

        private static void AttachOutput()
        {
            try
            {
                NativeMethods.AttachConsole(-1);
            }
            catch
            {
            }
            try
            {
                Encoding enc;
                try
                {
                    enc = Console.OutputEncoding;
                }
                catch
                {
                    enc = Encoding.UTF8;
                }
                if (enc.CodePage == 65001) enc = new UTF8Encoding(false);
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), enc) { AutoFlush = true });
                Console.SetError(new StreamWriter(Console.OpenStandardError(), enc) { AutoFlush = true });
            }
            catch
            {
            }
        }

        public static int Run(string arg)
        {
            AttachOutput();
            try
            {
                switch (Normalize(arg))
                {
                    case "knock":
                        return DoKnock();
                    case "list":
                        return DoList();
                    default:
                        PrintUsage();
                        return 0;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(I18n.T("Error: ", "Fehler: ") + ex.Message);
                return 1;
            }
        }

        public static void PrintUsage()
        {
            Console.WriteLine("Port2FA Client");
            Console.WriteLine(I18n.T("  Port2FAClient.exe                 Open window",
                                     "  Port2FAClient.exe                 Fenster öffnen"));
            Console.WriteLine(I18n.T("  Port2FAClient.exe /tray           Start minimized in system tray",
                                     "  Port2FAClient.exe /tray           minimiert im Infobereich starten"));
            Console.WriteLine(I18n.T("  Port2FAClient.exe <p2fa2://...>   Import access from link",
                                     "  Port2FAClient.exe <p2fa2://...>   Zugang aus Link importieren"));
            Console.WriteLine(I18n.T("  Port2FAClient.exe <file.p2fa>     Import access from file",
                                     "  Port2FAClient.exe <datei.p2fa>    Zugang aus Datei importieren"));
            Console.WriteLine(I18n.T("  Port2FAClient.exe /knock          Unlock all entries once (exit code 0 = all ok, 1 = error)",
                                     "  Port2FAClient.exe /knock          alle Zugänge einmal freischalten (Exitcode 0 = alle ok, 1 = Fehler)"));
            Console.WriteLine(I18n.T("  Port2FAClient.exe /list           List access entries (without secrets)",
                                     "  Port2FAClient.exe /list           Zugänge auflisten (ohne Geheimnisse)"));
        }

        private static bool LoadConfig(out ClientConfig cfg)
        {
            cfg = null;
            try
            {
                cfg = ClientStore.Load(out string problem);
                if (problem.Length > 0) Console.Error.WriteLine(problem);
                return true;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(I18n.T("Configuration could not be read: ", "Konfiguration konnte nicht gelesen werden: ") + ex.Message);
                return false;
            }
        }

        public static string ServerText(AccessEntry e)
        {
            string h = e.Host.Contains(":") ? "[" + e.Host + "]" : e.Host;
            return h + ":" + e.Port.ToString();
        }

        private static int DoKnock()
        {
            if (!LoadConfig(out ClientConfig cfg)) return 1;
            if (cfg.Entries.Count == 0)
            {
                Console.WriteLine(I18n.T("No access entries configured.", "Keine Zugänge eingerichtet."));
                return 1;
            }
            List<AccessEntry> entries = cfg.Entries;
            KnockReport[] reps = KnockRunner.KnockAll(entries, null);
            bool allOk = true;
            for (int i = 0; i < entries.Count; i++)
            {
                KnockReport r = reps[i];
                if (r == null)
                {
                    allOk = false;
                    Console.WriteLine(I18n.T("{0} ({1}): Error", "{0} ({1}): Fehler"), entries[i].Name, ServerText(entries[i]));
                    continue;
                }
                if (!r.IsSuccess) allOk = false;
                Console.WriteLine("{0} ({1}): {2}", entries[i].Name, ServerText(entries[i]), r.StatusText);
            }
            return allOk ? 0 : 1;
        }

        private static int DoList()
        {
            if (!LoadConfig(out ClientConfig cfg)) return 1;
            if (cfg.Entries.Count == 0)
            {
                Console.WriteLine(I18n.T("No access entries configured.", "Keine Zugänge eingerichtet."));
                return 0;
            }
            foreach (AccessEntry e in cfg.Entries)
            {
                string last = I18n.T("never", "nie");
                if (e.LastKnockUtc.Year > 2000) last = e.LastKnockUtc.ToLocalTime().ToString("g");
                string st;
                if (StatusInfo.TryParseOutcome(e.LastOutcome, out KnockOutcome outcome) && outcome != KnockOutcome.Error)
                {
                    st = StatusInfo.PlainText(outcome, "", "");
                }
                else
                {
                    st = string.IsNullOrEmpty(e.LastStatus) ? I18n.T("not yet unlocked", "noch nicht freigeschaltet") : e.LastStatus;
                }
                Console.WriteLine(I18n.T("{0} | {1} | ID {2} | {3} | last: {4}", "{0} | {1} | Nr. {2} | {3} | zuletzt: {4}"), e.Name, ServerText(e), e.LeaseId, st, last);
            }
            return 0;
        }
    }
}
