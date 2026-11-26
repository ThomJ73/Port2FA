using System;

namespace Port2FA.Core
{
    public sealed class NewLeaseResult
    {
        public Lease Lease;
        public byte[] Secret;
    }

    public static class LeaseAdmin
    {
        public static NewLeaseResult CreateLease(ConfigStore store, string name, string gates)
        {
            var res = new NewLeaseResult { Secret = Protocol.NewSecret() };
            store.MutateLeases(list =>
            {
                uint id = 1;
                foreach (var l in list)
                    if (l.Id >= id) id = l.Id + 1u;
                var n = new Lease
                {
                    Id = id,
                    Name = (name ?? "").Trim(),
                    Gates = string.IsNullOrWhiteSpace(gates) ? "*" : gates.Trim(),
                    Enabled = true
                };
                n.SetSecret(res.Secret);
                n.CreatedUtc = DateTime.UtcNow;
                list.Add(n);
                res.Lease = n;
                return true;
            });
            return res;
        }

        public static byte[] RegenerateSecret(ConfigStore store, uint id)
        {
            var secret = Protocol.NewSecret();
            bool found = false;
            store.MutateLeases(list =>
            {
                foreach (var l in list)
                {
                    if (l.Id == id)
                    {
                        l.SetSecret(secret);
                        l.PendingSecretProtected = "";
                        l.Ip = "";
                        found = true;
                        return true;
                    }
                }
                return false;
            });
            if (!found) throw new InvalidOperationException("Lease " + id + " nicht gefunden.");
            return secret;
        }

        public static void RevokeIp(ConfigStore store, uint id)
        {
            store.MutateLeases(list =>
            {
                foreach (var l in list)
                {
                    if (l.Id == id && l.Ip != "")
                    {
                        l.Ip = "";
                        return true;
                    }
                }
                return false;
            });
        }

        public static void Update(ConfigStore store, uint id, string name, bool enabled, string gates)
        {
            store.MutateLeases(list =>
            {
                foreach (var l in list)
                {
                    if (l.Id == id)
                    {
                        l.Name = (name ?? "").Trim();
                        l.Enabled = enabled;
                        l.Gates = string.IsNullOrWhiteSpace(gates) ? "*" : gates.Trim();
                        return true;
                    }
                }
                return false;
            });
        }

        public static void Delete(ConfigStore store, uint id) =>
            store.MutateLeases(list => list.RemoveAll(l => l.Id == id) > 0);

        public static string BuildLink(Port2FASettings settings, Lease lease, byte[] secret) =>
            ProvisioningUri.Build(
                string.IsNullOrWhiteSpace(settings.PublicHost) ? "SERVER" : settings.PublicHost,
                settings.ServicePort, lease.Id, lease.Name, secret);
    }
}
