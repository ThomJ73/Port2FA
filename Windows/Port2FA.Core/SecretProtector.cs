using System;
using System.Security.Cryptography;
using System.Text;

namespace Port2FA.Core
{
    /// <summary>DPAPI-Schutz für Geheimnisse (Server: LocalMachine, Clients: CurrentUser).</summary>
    public static class SecretProtector
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Port2FA.v2.secret");

        public static string Protect(byte[] data, DataProtectionScope scope = DataProtectionScope.LocalMachine) =>
            Convert.ToBase64String(ProtectedData.Protect(data, Entropy, scope));

        public static byte[] Unprotect(string b64, DataProtectionScope scope = DataProtectionScope.LocalMachine)
        {
            if (string.IsNullOrEmpty(b64)) return null;
            return ProtectedData.Unprotect(Convert.FromBase64String(b64), Entropy, scope);
        }
    }
}
