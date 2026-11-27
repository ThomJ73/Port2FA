using System;
using System.Collections.Generic;
using System.Linq;

namespace Port2FA.Core
{
    public interface IFirewallApplier
    {
        void ApplyRule(string name, string ports, string protocol, string remoteAddresses, string description);
        void RemoveRule(string name);
        List<string> ListManagedRuleNames();
    }

    public class RuleState
    {
        public string Ports;
        public string Protocol;
        public string RemoteAddresses;
    }

    public class FirewallRuleDetails
    {
        public string Name;
        public string Description;
        public string Grouping;
        public bool Enabled;
        public int Direction;
        public int Action;
        public int Protocol;
        public string LocalPorts;
        public string RemotePorts;
        public string LocalAddresses;
        public string RemoteAddresses;
        public int Profiles;
    }

    public class MemoryFirewall : IFirewallApplier
    {
        public readonly Dictionary<string, RuleState> Rules = new Dictionary<string, RuleState>(StringComparer.OrdinalIgnoreCase);
        public bool FailNext = false;

        public void ApplyRule(string name, string ports, string protocol, string remoteAddresses, string description)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("Firewall-Fehler (simuliert)");
            }
            Rules[name] = new RuleState { Ports = ports, Protocol = protocol, RemoteAddresses = remoteAddresses };
        }

        public void RemoveRule(string name) => Rules.Remove(name);

        public List<string> ListManagedRuleNames() =>
            Rules.Keys.Where(k => k.StartsWith("!Port2FA_", StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Windows-Firewall über COM HNetCfg.FwPolicy2 (erfordert Administratorrechte).</summary>
    public class WindowsFirewall : IFirewallApplier
    {
        private const int ActionAllow = 1;
        private const int DirIn = 1;
        private const int ProfilesAll = 0x7FFFFFFF;

        private static dynamic Policy() => Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));
        private static dynamic NewRule() => Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FWRule"));

        public void ApplyRule(string name, string ports, string protocol, string remoteAddresses, string description)
        {
            dynamic pol = Policy();
            dynamic rules = pol.Rules;
            dynamic rule = null;
            try { rule = rules.Item(name); }
            catch { rule = null; }

            bool isNew = rule == null;
            if (isNew) rule = NewRule();

            if (isNew)
            {
                rule.Name = name;
                rule.Direction = DirIn;
                rule.Action = ActionAllow;
                rule.Grouping = "Port2FA";
            }
            rule.Description = description;
            rule.Protocol = string.Equals(protocol, "UDP", StringComparison.OrdinalIgnoreCase) ? 17 : 6;
            rule.LocalPorts = ports;
            rule.RemoteAddresses = remoteAddresses;
            rule.Profiles = ProfilesAll;
            rule.Enabled = true;
            if (isNew) rules.Add(rule);
        }

        public void RemoveRule(string name)
        {
            try { Policy().Rules.Remove(name); }
            catch { }
        }

        public List<string> ListManagedRuleNames()
        {
            var res = new List<string>();
            foreach (dynamic r in Policy().Rules)
            {
                string n = r.Name as string;
                if (n != null && n.StartsWith("!Port2FA_", StringComparison.OrdinalIgnoreCase))
                    res.Add(n);
            }
            return res;
        }

        public FirewallRuleDetails GetRuleDetails(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            dynamic rules = Policy().Rules;
            dynamic r = null;
            try { r = rules.Item(name); }
            catch { return null; }
            if (r == null) return null;

            return new FirewallRuleDetails
            {
                Name = r.Name as string ?? name,
                Description = r.Description as string ?? "",
                Grouping = r.Grouping as string ?? "",
                Enabled = (bool)r.Enabled,
                Direction = (int)r.Direction,
                Action = (int)r.Action,
                Protocol = (int)r.Protocol,
                LocalPorts = r.LocalPorts as string ?? "*",
                RemotePorts = r.RemotePorts as string ?? "*",
                LocalAddresses = r.LocalAddresses as string ?? "*",
                RemoteAddresses = r.RemoteAddresses as string ?? "*",
                Profiles = (int)r.Profiles
            };
        }

        /// <summary>
        /// Gegenprüfung: sucht fremde aktive Eingangsregeln, die konkret einen der von Port2FA
        /// geschützten Gate-Ports (TCP/UDP) für ALLE Remote-Adressen offen halten (z. B. Standard-RDP-Regel).
        /// Generische Systemregeln ohne konkrete Portangabe (LocalPorts = "*") werden ignoriert.
        /// </summary>
        public List<string> FindExposingRules(IEnumerable<Gate> gates)
        {
            var res = new List<string>();
            var gateList = gates?.ToList() ?? new List<Gate>();
            if (gateList.Count == 0) return res;

            dynamic rules = Policy().Rules;
            foreach (dynamic r in rules)
            {
                try
                {
                    string n = r.Name as string;
                    if (n == null || n.StartsWith("!Port2FA_", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!(bool)r.Enabled || (int)r.Direction != DirIn || (int)r.Action != ActionAllow) continue;

                    string remote = r.RemoteAddresses as string;
                    if (!string.IsNullOrEmpty(remote) && remote.Trim() != "*") continue;

                    string lp = r.LocalPorts as string;
                    if (string.IsNullOrWhiteSpace(lp) || lp.Trim() == "*") continue;

                    int proto = (int)r.Protocol;
                    if (proto != 6 && proto != 17) continue;

                    foreach (var g in gateList)
                    {
                        int gp = string.Equals(g.Protocol, "UDP", StringComparison.OrdinalIgnoreCase) ? 17 : 6;
                        if (proto == gp && PortSpec.Overlaps(g.Ports, lp))
                        {
                            res.Add(n + "  (Gate " + g.Name + ", " + g.Protocol + " " + lp + ")");
                            break;
                        }
                    }
                }
                catch { }
            }
            return res;
        }

        public List<string> ProfileWarnings()
        {
            var res = new List<string>();
            dynamic pol = Policy();
            int[] profiles = { 1, 2, 4 };
            string[] names = { "Domäne", "Privat", "Öffentlich" };
            for (int i = 0; i <= 2; i++)
            {
                try
                {
                    if (!(bool)pol.FirewallEnabled[profiles[i]])
                        res.Add("Die Windows-Firewall ist im Profil " + names[i] + " AUS.");
                    else if ((int)pol.DefaultInboundAction[profiles[i]] == ActionAllow)
                        res.Add("Im Profil " + names[i] + " ist eingehender Verkehr standardmäßig ERLAUBT.");
                }
                catch { }
            }
            return res;
        }
    }
}
