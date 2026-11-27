using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Port2FA.Core;

namespace Port2FA.Client
{
    /// <summary>Ein zu importierender Zugang (enthaelt das Geheimnis nur im Speicher).</summary>
    public sealed class ImportRequest
    {
        public string Name = "";
        public string Host = "";
        public int Port;
        public uint LeaseId;
        public byte[] Secret;

        public string Key()
        {
            return AccessEntry.MakeKey(Host, Port, LeaseId);
        }

        public void Wipe()
        {
            if (Secret != null) Array.Clear(Secret, 0, Secret.Length);
        }
    }

    public static class ImportHelper
    {
        public const string LinkPrefix = "p2fa2://";

        public static bool LooksLikeLink(string text)
        {
            return !string.IsNullOrEmpty(text) && text.Trim().StartsWith(LinkPrefix, StringComparison.OrdinalIgnoreCase);
        }

        public static string SanitizeName(string name, string fallback)
        {
            var sb = new StringBuilder();
            foreach (char ch in name ?? "")
            {
                if (!char.IsControl(ch)) sb.Append(ch);
            }
            string s = sb.ToString().Trim();
            if (s.Length > 60) s = s.Substring(0, 60).Trim();
            if (s.Length == 0) s = fallback;
            return s;
        }

        public static bool TryParseLink(string text, out ImportRequest req, out string err)
        {
            req = null;
            err = "";
            if (string.IsNullOrWhiteSpace(text))
            {
                err = I18n.T("Please paste an access link (p2fa2://...).", "Bitte einen Zugangs-Link (p2fa2://...) einfügen.");
                return false;
            }
            if (text.Length > 2000)
            {
                err = I18n.T("The link is too long.", "Der Link ist zu lang.");
                return false;
            }
            if (!ProvisioningUri.TryParse(text, out string host, out int port, out uint id, out string name, out byte[] secret))
            {
                err = I18n.T("This is not a valid Port2FA link.", "Das ist kein gültiger Port2FA-Link.");
                return false;
            }
            req = new ImportRequest
            {
                Host = host,
                Port = port,
                LeaseId = id,
                Secret = secret,
                Name = SanitizeName(name, host)
            };
            return true;
        }

        /// <summary>Liest die erste Zeile einer .p2fa-Datei (der Link).</summary>
        public static bool TryReadFirstLine(string path, out string line, out string err)
        {
            line = "";
            err = "";
            try
            {
                var fi = new FileInfo(path);
                if (!fi.Exists)
                {
                    err = I18n.T("File not found: ", "Datei nicht gefunden: ") + path;
                    return false;
                }
                if (fi.Length > 16384)
                {
                    err = I18n.T("The file is too large for an access file.", "Die Datei ist zu groß für eine Zugangsdatei.");
                    return false;
                }
                using (var sr = new StreamReader(path, Encoding.UTF8, true))
                {
                    string l = sr.ReadLine();
                    line = (l ?? "").Trim();
                }
                if (line.Length == 0)
                {
                    err = I18n.T("The file is empty.", "Die Datei ist leer.");
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                err = I18n.T("File could not be read: ", "Datei konnte nicht gelesen werden: ") + ex.Message;
                return false;
            }
        }

        /// <summary>Kommandozeilenargument (Link oder .p2fa-Datei) in den Link-Text umsetzen.</summary>
        public static bool TryResolveArgument(string arg, out string linkText, out string err)
        {
            linkText = "";
            err = "";
            if (LooksLikeLink(arg))
            {
                linkText = arg.Trim();
                return true;
            }
            return TryReadFirstLine(arg, out linkText, out err);
        }

        public static bool Exists(ImportRequest req)
        {
            ClientConfig cfg = ClientStore.Load(out _);
            string key = req.Key();
            foreach (AccessEntry e in cfg.Entries)
            {
                if (e.Key() == key) return true;
            }
            return false;
        }

        /// <summary>Speichert den Zugang (ersetzt Geheimnis bei gleichem Host/Port/Lease). Liefert True, wenn ersetzt wurde.</summary>
        public static bool Apply(ImportRequest req)
        {
            string prot = SecretProtector.Protect(req.Secret, DataProtectionScope.CurrentUser);
            bool replaced = false;
            string key = req.Key();
            ClientStore.Update(cfg =>
            {
                AccessEntry target = null;
                foreach (AccessEntry e in cfg.Entries)
                {
                    if (e.Key() == key)
                    {
                        target = e;
                        break;
                    }
                }
                if (target == null)
                {
                    target = new AccessEntry();
                    cfg.Entries.Add(target);
                }
                else
                {
                    replaced = true;
                }
                target.Name = req.Name;
                target.Host = req.Host;
                target.Port = req.Port;
                target.LeaseId = req.LeaseId;
                target.SecretProtected = prot;
                target.LastStatus = I18n.T("Imported – not yet unlocked", "Importiert – noch nicht freigeschaltet");
                target.LastOutcome = "";
                target.LastKnockUtc = DateTime.MinValue;
            });
            return replaced;
        }
    }
}
