using System;
using System.Collections.Generic;
using System.Linq;

namespace Port2FA.Core
{
    public static class GateRules
    {
        public const string Prefix = "!Port2FA_";
        public const string ServiceRuleName = "!Port2FA_Service";

        public static string RuleName(Gate gate) => "!Port2FA_Gate_" + gate.Name;

        public static string RemoteAddresses(Gate gate, IEnumerable<Lease> leases)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(gate.AlwaysAllow))
            {
                foreach (var t in gate.AlwaysAllow.Split(','))
                {
                    var v = t.Trim();
                    if (v.Length > 0 && !parts.Contains(v, StringComparer.OrdinalIgnoreCase)) parts.Add(v);
                }
            }
            foreach (var l in leases)
            {
                if (l.Enabled && l.Ip != "" && l.AllowsGate(gate.Name) && !parts.Contains(l.Ip, StringComparer.OrdinalIgnoreCase))
                    parts.Add(l.Ip);
            }
            if (parts.Count == 0) parts.Add("127.0.0.1");
            return string.Join(",", parts);
        }

        public static void SyncAll(Port2FASettings settings, IEnumerable<Lease> leases, IFirewallApplier fw, ILog log)
        {
            var expected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            fw.ApplyRule(ServiceRuleName, settings.ServicePort.ToString(), "UDP", "*", "Port2FA: Klopf-Port (UDP) für Freischaltungen");
            expected.Add(ServiceRuleName);

            foreach (var g in settings.Gates)
            {
                var name = RuleName(g);
                fw.ApplyRule(name, PortSpec.Normalize(g.Ports), g.Protocol, RemoteAddresses(g, leases), "Port2FA: freigeschaltete Adressen für Gate " + g.Name);
                expected.Add(name);
            }

            foreach (var existing in fw.ListManagedRuleNames())
            {
                if (!expected.Contains(existing))
                {
                    fw.RemoveRule(existing);
                    log.Info("Veraltete Firewall-Regel entfernt: " + existing);
                }
            }
        }
    }
}
