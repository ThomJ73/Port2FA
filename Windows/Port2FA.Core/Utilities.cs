using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Port2FA.Core
{
    /// <summary>Normalisiert Quell-Adressen: IPv4 einzeln, IPv6 als /64-Präfix.</summary>
    public static class IpNormalizer
    {
        public static bool TryNormalize(IPAddress ip, out string result)
        {
            result = "";
            if (ip == null || ip.IsIPv6Multicast) return false;
            if (ip.AddressFamily == AddressFamily.InterNetworkV6 && ip.IsIPv4MappedToIPv6)
                ip = ip.MapToIPv4();

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                var b = ip.GetAddressBytes();
                if (b[0] == 0 || b[0] >= 224) return false;
                result = ip.ToString();
                return true;
            }
            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (ip.Equals(IPAddress.IPv6Any)) return false;
                if (ip.Equals(IPAddress.IPv6Loopback))
                {
                    result = "::1";
                    return true;
                }
                var b = ip.GetAddressBytes();
                for (int i = 8; i < 16; i++) b[i] = 0;
                result = new IPAddress(b) + "/64";
                return true;
            }
            return false;
        }
    }

    /// <summary>Port-Listen wie in der Windows-Firewall: "80,443,5000-5010".</summary>
    public static class PortSpec
    {
        public static bool TryParse(string text, out List<KeyValuePair<int, int>> ranges)
        {
            ranges = new List<KeyValuePair<int, int>>();
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Split(',');
            if (parts.Length > 200) return false;
            foreach (var raw in parts)
            {
                var p = raw.Trim();
                if (p.Length == 0) return false;
                int lo, hi;
                int dash = p.IndexOf('-');
                if (dash < 0)
                {
                    if (!int.TryParse(p, out lo)) return false;
                    hi = lo;
                }
                else
                {
                    if (!int.TryParse(p.Substring(0, dash).Trim(), out lo)) return false;
                    if (!int.TryParse(p.Substring(dash + 1).Trim(), out hi)) return false;
                }
                if (lo < 1 || hi > 65535 || lo > hi) return false;
                ranges.Add(new KeyValuePair<int, int>(lo, hi));
            }
            return true;
        }

        public static bool IsValid(string text) => TryParse(text, out _);

        public static string Normalize(string text)
        {
            if (!TryParse(text, out var r)) throw new FormatException("Ungültige Portliste: " + text);
            var sb = new StringBuilder();
            foreach (var kv in r)
            {
                if (sb.Length > 0) sb.Append(',');
                if (kv.Key == kv.Value) sb.Append(kv.Key);
                else sb.Append(kv.Key).Append('-').Append(kv.Value);
            }
            return sb.ToString();
        }

        public static bool Overlaps(string a, string b)
        {
            if (b != null && b.Trim() == "*") return true;
            if (!TryParse(a, out var ra) || !TryParse(b, out var rb)) return false;
            foreach (var x in ra)
                foreach (var y in rb)
                    if (x.Key <= y.Value && y.Key <= x.Value) return true;
            return false;
        }
    }

    /// <summary>Link zur Bereitstellung eines Leases: p2fa2://host:port/id?name=..&amp;key=..</summary>
    public static class ProvisioningUri
    {
        public static string Base64UrlEncode(byte[] b) =>
            Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] Base64UrlDecode(string s)
        {
            var t = s.Replace('-', '+').Replace('_', '/');
            switch (t.Length % 4)
            {
                case 2: t += "=="; break;
                case 3: t += "="; break;
                case 1: throw new FormatException("Base64");
            }
            return Convert.FromBase64String(t);
        }

        public static string Build(string host, int port, uint leaseId, string name, byte[] secret)
        {
            var h = host.Trim();
            if (h.Contains(":") && !h.StartsWith("[")) h = "[" + h + "]";
            return "p2fa2://" + h + ":" + port + "/" + leaseId +
                   "?name=" + Uri.EscapeDataString(name ?? "") + "&key=" + Base64UrlEncode(secret);
        }

        public static bool TryParse(string link, out string host, out int port, out uint leaseId, out string name, out byte[] secret)
        {
            host = ""; port = Protocol.DefaultServicePort; leaseId = 0; name = ""; secret = null;
            try
            {
                if (!Uri.TryCreate((link ?? "").Trim(), UriKind.Absolute, out var u) || u.Scheme != "p2fa2") return false;
                host = u.Host.Trim('[', ']');
                if (u.Port > 0) port = u.Port;
                if (!uint.TryParse(u.AbsolutePath.Trim('/'), out leaseId)) return false;
                foreach (var pair in u.Query.TrimStart('?').Split('&'))
                {
                    int i = pair.IndexOf('=');
                    if (i < 0) continue;
                    var k = pair.Substring(0, i);
                    var v = Uri.UnescapeDataString(pair.Substring(i + 1));
                    if (k == "name") name = v;
                    if (k == "key") secret = Base64UrlDecode(v);
                }
                return host.Length > 0 && secret != null && secret.Length == Protocol.SecretLength;
            }
            catch
            {
                return false;
            }
        }
    }
}
