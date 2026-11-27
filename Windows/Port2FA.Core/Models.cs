using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace Port2FA.Core
{
    /// <summary>Benannte Port-Gruppe mit eigener Firewall-Regel.</summary>
    public class Gate
    {
        public string Name { get; set; } = "";
        public string Ports { get; set; } = "";
        public string Protocol { get; set; } = "TCP";
        public string AlwaysAllow { get; set; } = "LocalSubnet";

        public Gate Clone() => new Gate { Name = Name, Ports = Ports, Protocol = Protocol, AlwaysAllow = AlwaysAllow };
    }

    [XmlRoot("Port2FASettings")]
    public class Port2FASettings
    {
        public int ServicePort { get; set; } = Protocol.DefaultServicePort;
        public string PublicHost { get; set; } = "";

        [XmlArray("Gates"), XmlArrayItem("Gate")]
        public List<Gate> Gates { get; set; } = new List<Gate>();

        private static readonly Regex NameRx = new Regex(@"^[A-Za-z0-9_\-]{1,32}$", RegexOptions.Compiled);
        private static readonly Regex AllowRx = new Regex(@"^[A-Za-z0-9:.\/\-\[\]]+$", RegexOptions.Compiled);

        public static Port2FASettings CreateDefault()
        {
            var s = new Port2FASettings();
            s.Gates.Add(new Gate { Name = "ControlledPorts", Ports = "3389", Protocol = "TCP", AlwaysAllow = "LocalSubnet" });
            return s;
        }

        public Gate FindGate(string name)
        {
            foreach (var g in Gates)
                if (string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)) return g;
            return null;
        }

        public string Validate()
        {
            if (ServicePort < 1 || ServicePort > 65535) return "ServicePort muss 1-65535 sein.";
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in Gates)
            {
                if (g.Name == null || !NameRx.IsMatch(g.Name))
                    return "Ungültiger Gate-Name '" + g.Name + "' (erlaubt: A-Z a-z 0-9 _ -, max. 32).";
                if (string.Equals(g.Name, "Service", StringComparison.OrdinalIgnoreCase))
                    return "Der Gate-Name 'Service' ist reserviert.";
                if (!seen.Add(g.Name)) return "Gate-Name doppelt: " + g.Name;
                if (!PortSpec.IsValid(g.Ports)) return "Ungültige Ports im Gate '" + g.Name + "': " + g.Ports;
                if (g.Protocol != "TCP" && g.Protocol != "UDP") return "Protokoll im Gate '" + g.Name + "' muss TCP oder UDP sein.";
                if (!string.IsNullOrWhiteSpace(g.AlwaysAllow))
                {
                    foreach (var tok in g.AlwaysAllow.Split(','))
                    {
                        var t = tok.Trim();
                        if (t.Length == 0 || !AllowRx.IsMatch(t))
                            return "Ungültige Adresse in 'Immer erlaubt' (Gate " + g.Name + "): " + tok;
                    }
                }
            }
            return "";
        }

        public Port2FASettings Clone()
        {
            var s = new Port2FASettings { ServicePort = ServicePort, PublicHost = PublicHost };
            foreach (var g in Gates) s.Gates.Add(g.Clone());
            return s;
        }
    }

    public class Lease
    {
        public uint Id { get; set; }
        public string Name { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public string Gates { get; set; } = "*";
        public string SecretProtected { get; set; } = "";
        public string PendingSecretProtected { get; set; } = "";
        public string Ip { get; set; } = "";
        public long LastSeenTicks { get; set; }
        public long CreatedTicks { get; set; }
        public int KnockCount { get; set; }
        public int IpChangeCount { get; set; }

        [XmlIgnore]
        public DateTime LastSeenUtc
        {
            get => LastSeenTicks <= 0 ? DateTime.MinValue : new DateTime(LastSeenTicks, DateTimeKind.Utc);
            set => LastSeenTicks = value == DateTime.MinValue ? 0L : value.ToUniversalTime().Ticks;
        }

        [XmlIgnore]
        public DateTime CreatedUtc
        {
            get => CreatedTicks <= 0 ? DateTime.MinValue : new DateTime(CreatedTicks, DateTimeKind.Utc);
            set => CreatedTicks = value == DateTime.MinValue ? 0L : value.ToUniversalTime().Ticks;
        }

        [XmlIgnore]
        public bool HasPending => !string.IsNullOrEmpty(PendingSecretProtected);

        public byte[] GetSecret()
        {
            try { return SecretProtector.Unprotect(SecretProtected); }
            catch { return null; }
        }

        public byte[] GetPendingSecret()
        {
            try { return SecretProtector.Unprotect(PendingSecretProtected); }
            catch { return null; }
        }

        public void SetSecret(byte[] secret) => SecretProtected = SecretProtector.Protect(secret);
        public void SetPendingSecret(byte[] secret) => PendingSecretProtected = secret == null ? "" : SecretProtector.Protect(secret);

        public bool AllowsGate(string gateName)
        {
            if (string.IsNullOrWhiteSpace(Gates) || Gates.Trim() == "*") return true;
            foreach (var g in Gates.Split(','))
                if (string.Equals(g.Trim(), gateName, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }

    [XmlRoot("Port2FALeases")]
    public class LeaseDb
    {
        [XmlArray("Leases"), XmlArrayItem("Lease")]
        public List<Lease> Leases { get; set; } = new List<Lease>();
    }
}
