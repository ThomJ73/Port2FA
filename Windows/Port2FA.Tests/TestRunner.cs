using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using Port2FA.Core;

namespace Port2FA.Tests
{
    public static class TestRunner
    {
        private static int _failed;
        private static int _passed;

        public static void Check(bool cond, string msg)
        {
            if (cond) _passed++;
            else { _failed++; Console.WriteLine("  FEHLER: " + msg); }
        }

        private static void Run(string name, Action t)
        {
            Console.WriteLine("* " + name);
            try { t(); }
            catch (Exception ex) { _failed++; Console.WriteLine("  AUSNAHME: " + ex); }
        }

        public static int Main(string[] args)
        {
            Run("Protokoll-Testvektoren", TestVectors);
            Run("Antwort-Prüfung (Manipulation)", TestResponseTamper);
            Run("IP-Normalisierung", TestIp);
            Run("Port-Listen", TestPorts);
            Run("Bereitstellungs-Link", TestUri);
            Run("Lease-Ablauf (Zustandsmaschine)", TestLifecycle);
            Run("Schutzmechanismen", TestProtection);
            Run("Gates und Firewall", TestGates);
            Run("Firewall-Ausfall und Wiederholung", TestFirewallFailure);
            Run("Manager-Änderungen im laufenden Betrieb", TestLiveChanges);
            Run("Geheimnisse nicht im Klartext", TestNoPlaintext);
            Run("Parallele Dateizugriffe", TestConcurrency);
            Run("v1-XML-Migration", TestLegacyV1Migration);
            Run("Zweisprachigkeit (I18n)", TestI18n);
            Run("UDP-Ende-zu-Ende (Loopback)", TestUdpEndToEnd);
            Console.WriteLine();
            Console.WriteLine("Bestanden: {0}  Fehlgeschlagen: {1}", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static ConfigStore TempStore() =>
            new ConfigStore(Path.Combine(Path.GetTempPath(), "p2fa_test_" + Guid.NewGuid().ToString("N")), false);

        private static byte[] Sec(int n)
        {
            var b = new byte[32];
            for (int i = 0; i < 32; i++) b[i] = (byte)((n + i) & 255);
            return b;
        }

        private static bool Eq(byte[] a, byte[] b) =>
            a == null || b == null ? a == b : a.Length == b.Length && Protocol.ConstantTimeEquals(a, 0, b, 0, a.Length);

        private class Rig
        {
            public ConfigStore Store;
            public MemoryFirewall Fw = new MemoryFirewall();
            public ListLog Log = new ListLog();
            public KnockProcessor Proc;
            public DateTime Now = new DateTime(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            public Rig()
            {
                Store = TempStore();
                Proc = new KnockProcessor(Store, Fw, Log, () => Now);
            }

            public long Unix() => Protocol.UnixSeconds(Now);
            public byte[] Pkt(uint id, byte[] secret, long tsOffset = 0) => Protocol.BuildRequest(id, secret, Unix() + tsOffset, Protocol.NewNonce());

            public KnockResponse Knock(uint id, byte[] secret, string ip, long tsOffset = 0)
            {
                var nonce = Protocol.NewNonce();
                var p = Protocol.BuildRequest(id, secret, Unix() + tsOffset, nonce);
                var r = Proc.Process(p, IPAddress.Parse(ip));
                if (r == null) return null;
                if (Protocol.TryParseResponse(r, secret, nonce, out var resp)) return resp;
                throw new InvalidOperationException("Antwort konnte nicht geprüft werden");
            }

            public string Remote(string gate) => Fw.Rules.TryGetValue("!Port2FA_" + gate, out var st) ? st.RemoteAddresses : "<keine Regel>";

            public NewLeaseResult NewLease(string gates = "*")
            {
                var r = LeaseAdmin.CreateLease(Store, "Test", gates);
                Proc.Reload(true);
                return r;
            }
        }

        private static void TestVectors()
        {
            var k = Sec(0);
            var nonce = new byte[16];
            for (int i = 0; i < 16; i++) nonce[i] = (byte)(16 + i);
            var req = Protocol.BuildRequest(7u, k, 1700000000L, nonce);
            Check(Protocol.ToHex(req) == "a200000007000000006553f100101112131415161718191a1b1c1d1e1f01967f9b7d5c93dbfac0073e0958b309690c922e30fb8384f6c052bc38a4b042c9", "Anfrage-Vektor");
            var nw = new byte[32];
            for (int i = 0; i < 32; i++) nw[i] = (byte)(100 + i);
            var rn = Protocol.BuildResponse(ResponseStatus.NewSecret, nonce, 1700000001L, k, nw);
            Check(Protocol.ToHex(rn) == "a201101112131415161718191a1b1c1d1e1f000000006553f101a1d797ec91e070c99c508238d8fcbbc39c232d9bb30b4f7bfb610fbbd0816553afafc7babb72d80ae6b268838b371df414dfddb087714efe5bcaeabb5693d4d3", "Antwort-NEU-Vektor");
            var ok = Protocol.BuildResponse(ResponseStatus.Ok, nonce, 1700000001L, k, null);
            Check(Protocol.ToHex(ok) == "a200101112131415161718191a1b1c1d1e1f000000006553f101918b4e2b8f466ac5377c2448f5f14aa3d2ffde143fa632e9107975832039d7aa", "Antwort-OK-Vektor");
            var ck = Protocol.BuildResponse(ResponseStatus.ClockSkew, nonce, 1700000001L, k, null);
            Check(Protocol.ToHex(ck) == "a202101112131415161718191a1b1c1d1e1f000000006553f101283ef1d6e44c4642ce632982fb1216b37872df32e5a3db3872815c7c377a4984", "Antwort-UHR-Vektor");
            Check(Protocol.VerifyRequest(req, k, out var parsed) && parsed.LeaseId == 7u && parsed.Timestamp == 1700000000L, "Anfrage prüfen");
            Check(Protocol.TryParseResponse(rn, k, nonce, out var resp) && resp.Status == ResponseStatus.NewSecret && Eq(resp.NewSecret, nw), "Antwort NEU entschlüsseln");
        }

        private static void TestResponseTamper()
        {
            var k = Sec(1);
            var nonce = Protocol.NewNonce();
            var r = Protocol.BuildResponse(ResponseStatus.NewSecret, nonce, 1L, k, Sec(50));
            for (int i = 0; i < r.Length; i++)
            {
                var c = (byte[])r.Clone();
                c[i] ^= 1;
                if (Protocol.TryParseResponse(c, k, nonce, out _)) { Check(false, "Manipulation an Byte " + i + " nicht erkannt"); return; }
            }
            Check(true, "");
            Check(!Protocol.TryParseResponse(r, k, Protocol.NewNonce(), out _), "falsche Nonce muss abgelehnt werden");
            Check(!Protocol.TryParseResponse(r, Sec(2), nonce, out _), "falscher Schlüssel muss abgelehnt werden");
        }

        private static void TestIp()
        {
            Check(IpNormalizer.TryNormalize(IPAddress.Parse("203.0.113.5"), out var s) && s == "203.0.113.5", "IPv4");
            Check(IpNormalizer.TryNormalize(IPAddress.Parse("::ffff:203.0.113.5"), out s) && s == "203.0.113.5", "IPv4-mapped");
            Check(IpNormalizer.TryNormalize(IPAddress.Parse("2001:db8:1:2:aaaa:bbbb:cccc:dddd"), out s) && s == "2001:db8:1:2::/64", "IPv6 /64, war: " + s);
            Check(IpNormalizer.TryNormalize(IPAddress.Parse("::1"), out s) && s == "::1", "IPv6 Loopback");
            Check(!IpNormalizer.TryNormalize(IPAddress.Any, out _), "0.0.0.0");
            Check(!IpNormalizer.TryNormalize(IPAddress.Parse("224.0.0.1"), out _), "Multicast");
            Check(!IpNormalizer.TryNormalize(IPAddress.Broadcast, out _), "Broadcast");
            Check(!IpNormalizer.TryNormalize(IPAddress.IPv6Any, out _), "::");
        }

        private static void TestPorts()
        {
            Check(PortSpec.Normalize(" 80, 443,5000-5010") == "80,443,5000-5010", "Normalisieren");
            Check(!PortSpec.IsValid(""), "leer");
            Check(!PortSpec.IsValid("0"), "0");
            Check(!PortSpec.IsValid("70000"), "70000");
            Check(!PortSpec.IsValid("5-3"), "5-3");
            Check(!PortSpec.IsValid("80,,443"), "leeres Element");
            Check(!PortSpec.IsValid("abc"), "Text");
            Check(PortSpec.Overlaps("3389", "3380-3400"), "Überschneidung Bereich");
            Check(!PortSpec.Overlaps("3389", "80,443"), "keine Überschneidung");
            Check(PortSpec.Overlaps("3389", "*"), "Stern");
            Check(!PortSpec.Overlaps("3389", "RPC"), "Schlüsselwort");
        }

        private static void TestUri()
        {
            var secret = Sec(9);
            var link = ProvisioningUri.Build("server.example.com", 3390, 12u, "Müller & Söhne", secret);
            Check(ProvisioningUri.TryParse(link, out var h, out var p, out var id, out var n, out var s) &&
                  h == "server.example.com" && p == 3390 && id == 12u && n == "Müller & Söhne" && Eq(s, secret), "Round-Trip, Link: " + link);
            link = ProvisioningUri.Build("2001:db8::1", 4000, 1u, "v6", secret);
            Check(ProvisioningUri.TryParse(link, out h, out p, out id, out n, out s) && h == "2001:db8::1" && p == 4000, "IPv6-Host, Link: " + link);
            Check(!ProvisioningUri.TryParse("http://x/1?key=abc", out _, out _, out _, out _, out _), "falsches Schema");
            Check(!ProvisioningUri.TryParse("p2fa2://x:1/1?key=AAAA", out _, out _, out _, out _, out _), "kurzer Schlüssel");
        }

        private static void TestLifecycle()
        {
            var t = new Rig();
            var nl = t.NewLease();
            uint id = nl.Lease.Id;
            Check(t.Fw.Rules.ContainsKey("!Port2FA_Service") && t.Fw.Rules["!Port2FA_Service"].Protocol == "UDP", "Dienstregel (UDP) vorhanden");
            Check(t.Remote("ControlledPorts") == "LocalSubnet", "vor dem Klopfen nur LocalSubnet, war: " + t.Remote("ControlledPorts"));

            var s0 = nl.Secret;
            var r1 = t.Knock(id, s0, "203.0.113.5");
            Check(r1 != null && r1.Status == ResponseStatus.NewSecret, "erstes Klopfen liefert neues Geheimnis");
            var s1 = r1.NewSecret;
            Check(!Eq(s0, s1), "neues Geheimnis unterscheidet sich");
            Check(t.Remote("ControlledPorts") == "LocalSubnet,203.0.113.5", "IP freigeschaltet, war: " + t.Remote("ControlledPorts"));

            var p = t.Pkt(id, s0);
            Check(t.Proc.Process(p, IPAddress.Parse("203.0.113.5")) != null, "Paket wird einmal akzeptiert");
            Check(t.Proc.Process(p, IPAddress.Parse("203.0.113.5")) == null, "Replay wird verworfen");
            Check(t.Proc.Process(p, IPAddress.Parse("198.51.100.99")) == null, "Replay von fremder IP wird verworfen");
            Check(t.Remote("ControlledPorts") == "LocalSubnet,203.0.113.5", "Replay ändert die Freischaltung nicht");

            var r2 = t.Knock(id, s0, "203.0.113.5");
            Check(r2 != null && r2.Status == ResponseStatus.NewSecret && Eq(r2.NewSecret, s1), "verlorene Antwort: gleiches Geheimnis wird erneut geliefert");

            var r3 = t.Knock(id, s1, "203.0.113.5");
            Check(r3 != null && r3.Status == ResponseStatus.Ok, "mit neuem Geheimnis, gleiche IP -> OK");
            Check(t.Knock(id, s0, "203.0.113.5") == null, "altes Geheimnis ist nach Benutzung des neuen ungültig");

            var r4 = t.Knock(id, s1, "198.51.100.7");
            Check(r4 != null && r4.Status == ResponseStatus.NewSecret, "neue IP -> neues Geheimnis");
            Check(t.Remote("ControlledPorts") == "LocalSubnet,198.51.100.7", "alte IP entfernt, neue freigeschaltet, war: " + t.Remote("ControlledPorts"));
            var s2 = r4.NewSecret;
            Check(t.Knock(id, s2, "198.51.100.7").Status == ResponseStatus.Ok, "danach OK");

            t.Now = t.Now.AddDays(30);
            t.Proc.Reload(true);
            Check(t.Remote("ControlledPorts") == "LocalSubnet,198.51.100.7", "kein Ablauf: IP bleibt nach 30 Tagen freigeschaltet");
        }

        private static void TestProtection()
        {
            var t = new Rig();
            var nl = t.NewLease();
            uint id = nl.Lease.Id;

            Check(t.Knock(id, Sec(77), "203.0.113.5") == null, "falscher Schlüssel -> keine Antwort");
            Check(t.Knock(id + 5u, nl.Secret, "203.0.113.5") == null, "unbekannte Lease -> keine Antwort");
            Check(t.Remote("ControlledPorts") == "LocalSubnet", "nichts freigeschaltet");

            var skew = t.Knock(id, nl.Secret, "203.0.113.5", 500);
            Check(skew != null && skew.Status == ResponseStatus.ClockSkew, "Uhr zu weit vorn -> UHR");
            var old = t.Knock(id, nl.Secret, "203.0.113.5", -10);
            Check(old != null && old.Status == ResponseStatus.ClockSkew, "Zeitstempel vor Dienststart -> UHR");
            Check(t.Remote("ControlledPorts") == "LocalSubnet", "Uhr-Fehler schaltet nichts frei");

            LeaseAdmin.Update(t.Store, id, "Test", false, "*");
            t.Now = t.Now.AddSeconds(2);
            var dis = t.Knock(id, nl.Secret, "203.0.113.5");
            Check(dis != null && dis.Status == ResponseStatus.Disabled, "deaktivierte Lease -> AUS");
            Check(t.Remote("ControlledPorts") == "LocalSubnet", "deaktiviert schaltet nichts frei");

            Check(t.Proc.Process(new byte[62], IPAddress.Parse("203.0.113.5")) == null, "Nullpaket");
            Check(t.Proc.Process(new byte[10], IPAddress.Parse("203.0.113.5")) == null, "zu kurz");
            Check(t.Proc.Process(null, IPAddress.Parse("203.0.113.5")) == null, "null");

            var t2 = new Rig();
            var nl2 = t2.NewLease();
            var bad = Sec(3);
            for (int i = 1; i <= 40; i++)
                t2.Proc.Process(t2.Pkt(nl2.Lease.Id, bad), IPAddress.Parse("203.0.113.9"));
            Check(t2.Knock(nl2.Lease.Id, nl2.Secret, "203.0.113.9") == null, "nach Flut wird auch ein gültiges Paket von dieser IP verworfen");
            Check(t2.Knock(nl2.Lease.Id, nl2.Secret, "203.0.113.10") != null, "andere IP ist nicht betroffen");
            int warns = t2.Log.Lines.Count(l => l.StartsWith("WARN"));
            Check(warns <= 2, "Log wird gedrosselt (Warnungen: " + warns + ")");
        }

        private static void TestGates()
        {
            var t = new Rig();
            t.Store.MutateSettings(s => { s.Gates.Add(new Gate { Name = "Web", Ports = "80, 443,8000-8100", Protocol = "TCP", AlwaysAllow = "" }); return true; });
            t.Proc.Reload(true);
            var web = t.NewLease("Web");
            var rdp = t.NewLease("ControlledPorts");
            var both = t.NewLease("*");
            t.Knock(web.Lease.Id, web.Secret, "203.0.113.1");
            t.Knock(rdp.Lease.Id, rdp.Secret, "203.0.113.2");
            t.Knock(both.Lease.Id, both.Secret, "203.0.113.3");
            Check(t.Remote("ControlledPorts") == "LocalSubnet,203.0.113.2,203.0.113.3", "RDP-Regel, war: " + t.Remote("ControlledPorts"));
            Check(t.Remote("Web") == "203.0.113.1,203.0.113.3", "Web-Regel (ohne AlwaysAllow), war: " + t.Remote("Web"));
            Check(t.Fw.Rules["!Port2FA_Web"].Ports == "80,443,8000-8100", "Web-Ports");
            Check(t.Fw.Rules["!Port2FA_ControlledPorts"].Protocol == "TCP", "Protokoll TCP");

            var empty = GateRules.RemoteAddresses(new Gate { Name = "X", Ports = "1", AlwaysAllow = "" }, new List<Lease>());
            Check(empty == "127.0.0.1", "leere Liste fällt auf Loopback zurück, war: " + empty);

            t.Store.MutateSettings(s => s.Gates.RemoveAll(g => g.Name == "Web") > 0);
            t.Proc.Reload(true);
            Check(!t.Fw.Rules.ContainsKey("!Port2FA_Web"), "entferntes Gate -> Regel entfernt");

            bool threw = false;
            try { t.Store.MutateSettings(s => { s.Gates.Add(new Gate { Name = "Bad Name!", Ports = "1" }); return true; }); }
            catch (InvalidOperationException) { threw = true; }
            Check(threw, "ungültiger Gate-Name wird abgelehnt");

            var t3 = new Rig();
            var v6 = t3.NewLease();
            t3.Knock(v6.Lease.Id, v6.Secret, "2001:db8:1:2:aaaa:bbbb:cccc:dddd");
            Check(t3.Remote("ControlledPorts") == "LocalSubnet,2001:db8:1:2::/64", "IPv6 als /64, war: " + t3.Remote("ControlledPorts"));
        }

        private static void TestFirewallFailure()
        {
            var t = new Rig();
            var nl = t.NewLease();
            uint id = nl.Lease.Id;
            t.Fw.FailNext = true;
            Check(t.Knock(id, nl.Secret, "203.0.113.5") == null, "bei Firewall-Fehler keine Antwort");
            Check(t.Proc.FirewallDirty, "Firewall als veraltet markiert");
            Check(t.Proc.ApplyFirewall(), "Wiederholung gelingt");
            Check(t.Remote("ControlledPorts") == "LocalSubnet,203.0.113.5", "Regel stimmt nach der Wiederholung, war: " + t.Remote("ControlledPorts"));
            var r = t.Knock(id, nl.Secret, "203.0.113.5");
            Check(r != null && r.Status == ResponseStatus.NewSecret, "Wiederholung des Clients bekommt das ausstehende Geheimnis");
        }

        private static void TestLiveChanges()
        {
            var t = new Rig();
            var a = t.NewLease();
            t.Knock(a.Lease.Id, a.Secret, "203.0.113.5");
            Check(t.Remote("ControlledPorts").Contains("203.0.113.5"), "IP frei");

            LeaseAdmin.RevokeIp(t.Store, a.Lease.Id);
            t.Proc.Reload();
            Check(!t.Remote("ControlledPorts").Contains("203.0.113.5"), "Entzug wird übernommen, war: " + t.Remote("ControlledPorts"));

            var b = LeaseAdmin.CreateLease(t.Store, "Neu", "*");
            t.Now = t.Now.AddSeconds(2);
            var r = t.Knock(b.Lease.Id, b.Secret, "203.0.113.6");
            Check(r != null && r.Status == ResponseStatus.NewSecret, "neue Lease wird ohne Neustart erkannt");

            var ns = LeaseAdmin.RegenerateSecret(t.Store, b.Lease.Id);
            t.Proc.Reload();
            Check(!t.Remote("ControlledPorts").Contains("203.0.113.6"), "Neu-Bereitstellung entzieht die IP");
            t.Now = t.Now.AddSeconds(2);
            Check(t.Knock(b.Lease.Id, b.Secret, "203.0.113.6") == null, "altes Geheimnis ungültig");
            Check(t.Knock(b.Lease.Id, ns, "203.0.113.6") != null, "neues Geheimnis gültig");

            LeaseAdmin.Delete(t.Store, a.Lease.Id);
            t.Now = t.Now.AddSeconds(2);
            Check(t.Knock(a.Lease.Id, a.Secret, "203.0.113.5") == null, "gelöschte Lease antwortet nicht");
        }

        private static void TestNoPlaintext()
        {
            var t = new Rig();
            var nl = t.NewLease();
            t.Knock(nl.Lease.Id, nl.Secret, "203.0.113.5");
            var xml = File.ReadAllText(t.Store.LeasesPath);
            Check(!xml.Contains(Protocol.ToHex(nl.Secret)), "Geheimnis (hex) nicht im Klartext");
            Check(!xml.Contains(Convert.ToBase64String(nl.Secret)), "Geheimnis (base64) nicht im Klartext");
            Check(!xml.Contains(ProvisioningUri.Base64UrlEncode(nl.Secret)), "Geheimnis (base64url) nicht im Klartext");
            var l = t.Store.LoadLeases()[0];
            Check(l.GetSecret() != null && l.HasPending, "Geheimnisse sind über DPAPI wieder lesbar");
        }

        private static void TestConcurrency()
        {
            var store = TempStore();
            var threads = new List<Thread>();
            for (int w = 1; w <= 4; w++)
            {
                var th = new Thread(() => { for (int i = 1; i <= 15; i++) LeaseAdmin.CreateLease(store, "t", "*"); });
                threads.Add(th);
                th.Start();
            }
            foreach (var th in threads) th.Join();
            var list = store.LoadLeases();
            Check(list.Count == 60, "alle 60 Leases vorhanden, gefunden: " + list.Count);
            Check(list.Select(l => l.Id).Distinct().Count() == 60, "alle Ids eindeutig");
        }

        private static void TestLegacyV1Migration()
        {
            var store = TempStore();
            File.WriteAllText(store.SettingsPath, "<?xml version=\"1.0\" standalone=\"yes\"?><DocumentElement><Settings><ManagedPort>3399,443</ManagedPort><ServicePort>3400</ServicePort></Settings></DocumentElement>");
            File.WriteAllText(store.LeasesPath, "<?xml version=\"1.0\" standalone=\"yes\"?><DocumentElement><Leases><ID>1</ID><Name>Alt</Name><Passwort>1234</Passwort></Leases></DocumentElement>");
            var s = store.LoadSettings();
            var l = store.LoadLeases();
            Check(s.ServicePort == 3400, "v1 ServicePort übernommen, war: " + s.ServicePort);
            Check(s.Gates.Count == 1 && s.Gates[0].Ports == "3399,443", "v1 ManagedPort übernommen, war: " + (s.Gates.Count > 0 ? s.Gates[0].Ports : "-"));
            Check(l.Count == 0, "v1 Leases leer gestartet");
            Check(Directory.GetFiles(store.Directory, "Settings.xml.v1.*.bak").Length == 1, "v1 Settings gesichert");
            Check(Directory.GetFiles(store.Directory, "Leases.xml.v1.*.bak").Length == 1, "v1 Leases gesichert");
        }

        private static void TestI18n()
        {
            I18n.SetLanguage("en", false);
            Check(!I18n.IsGerman && I18n.T("Hello", "Hallo") == "Hello", "Englisch Standard");
            int fired = 0;
            EventHandler h = (s, e) => fired++;
            I18n.LanguageChanged += h;
            try
            {
                I18n.SetLanguage("de-DE", false);
                Check(I18n.IsGerman && I18n.T("Hello", "Hallo") == "Hallo" && fired == 1, "Umschalten auf Deutsch");
                I18n.SetLanguage("fr", false);
                Check(I18n.CurrentLanguage == "fr" && I18n.T("Hello", "Hallo") == "Bonjour" && fired == 2, "Französisch");
                I18n.SetLanguage("es", false);
                Check(I18n.CurrentLanguage == "es" && I18n.T("Hello", "Hallo") == "Hola" && fired == 3, "Spanisch");
                I18n.SetLanguage("it", false);
                Check(I18n.CurrentLanguage == "it" && I18n.T("Hello", "Hallo") == "Ciao" && fired == 4, "Italienisch");
                I18n.SetLanguage("en", false);
                Check(!I18n.IsGerman && I18n.CurrentLanguage == "en" && fired == 5, "Zurück auf Englisch");
            }
            finally { I18n.LanguageChanged -= h; }
        }

        private static void TestUdpEndToEnd()
        {
            var store = TempStore();
            var fw = new MemoryFirewall();
            var log = new ListLog();
            var proc = new KnockProcessor(store, fw, log);
            var nl = LeaseAdmin.CreateLease(store, "E2E", "*");
            proc.Reload(true);
            var srv = new UdpKnockServer(proc, log);
            srv.Start(0);
            try
            {
                int port = srv.Port;
                Check(port > 0, "Server hat einen Port");
                var r1 = KnockClient.Knock("127.0.0.1", port, nl.Lease.Id, nl.Secret, 2000, 2);
                Check(r1.Outcome == KnockOutcome.NewSecret && r1.NewSecret != null, "UDP: erstes Klopfen, war: " + r1.Outcome + " " + r1.Message);
                Check(fw.Rules["!Port2FA_ControlledPorts"].RemoteAddresses == "LocalSubnet,127.0.0.1", "UDP: Loopback freigeschaltet");
                var r2 = KnockClient.Knock("127.0.0.1", port, nl.Lease.Id, r1.NewSecret, 2000, 2);
                Check(r2.Outcome == KnockOutcome.Ok, "UDP: zweites Klopfen mit neuem Geheimnis -> OK, war: " + r2.Outcome);
                var r3 = KnockClient.Knock("127.0.0.1", port, nl.Lease.Id, nl.Secret, 400, 1);
                Check(r3.Outcome == KnockOutcome.NoReply, "UDP: altes Geheimnis -> keine Antwort, war: " + r3.Outcome);
            }
            finally { srv.Stop(); }
        }
    }
}
