using System;
using System.Collections.Generic;
using System.Drawing;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Port2FA.Core;

namespace Port2FA.Client
{
    public enum StatusKind
    {
        Neutral,
        Good,
        Warn,
        Bad
    }

    /// <summary>Klartext, Farbe und Symbol fuer Klopf-Ergebnisse.</summary>
    public static class StatusInfo
    {
        public static string PlainText(KnockOutcome outcome, string message, string saveError)
        {
            if (!string.IsNullOrEmpty(saveError))
            {
                return I18n.T("Unlocked, but the new secret could NOT be saved: ",
                              "Freigeschaltet, aber das neue Geheimnis konnte NICHT gespeichert werden: ") + saveError;
            }
            switch (outcome)
            {
                case KnockOutcome.Ok:
                    return I18n.T("Unlocked", "Freigeschaltet");
                case KnockOutcome.NewSecret:
                    return I18n.T("Unlocked (new IP)", "Freigeschaltet (neue IP)");
                case KnockOutcome.ClockSkew:
                    return I18n.T("Device clock out of sync", "Uhrzeit dieses Geräts stimmt nicht");
                case KnockOutcome.Disabled:
                    return I18n.T("Access disabled", "Zugang deaktiviert");
                case KnockOutcome.NoReply:
                    return I18n.T("No reply (server unreachable or access invalid)",
                                  "Keine Antwort (Server nicht erreichbar oder Zugang ungültig)");
                default:
                    return string.IsNullOrWhiteSpace(message) ? I18n.T("Unknown error", "Unbekannter Fehler") : message.Trim();
            }
        }

        public static StatusKind KindOf(KnockOutcome outcome)
        {
            switch (outcome)
            {
                case KnockOutcome.Ok:
                case KnockOutcome.NewSecret:
                    return StatusKind.Good;
                case KnockOutcome.ClockSkew:
                case KnockOutcome.Disabled:
                    return StatusKind.Warn;
                default:
                    return StatusKind.Bad;
            }
        }

        public static bool IsSuccess(KnockOutcome outcome)
        {
            return outcome == KnockOutcome.Ok || outcome == KnockOutcome.NewSecret;
        }

        public static bool TryParseOutcome(string name, out KnockOutcome outcome)
        {
            outcome = KnockOutcome.Error;
            if (string.IsNullOrEmpty(name)) return false;
            if (!Enum.TryParse(name, true, out KnockOutcome v)) return false;
            if (!Enum.IsDefined(typeof(KnockOutcome), v)) return false;
            outcome = v;
            return true;
        }

        public static string Symbol(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Good:
                    return "\u2714";   // Haken
                case StatusKind.Warn:
                    return "\u26A0";   // Warndreieck
                case StatusKind.Bad:
                    return "\u2716";   // Kreuz
                default:
                    return "\u25CB";   // leerer Kreis
            }
        }

        public static Color ColorOf(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Good:
                    return Color.FromArgb(0, 128, 0);
                case StatusKind.Warn:
                    return Color.FromArgb(200, 110, 0);
                case StatusKind.Bad:
                    return Color.FromArgb(192, 0, 0);
                default:
                    return Color.DimGray;
            }
        }
    }

    /// <summary>Ergebnis des Klopfens bei einem Zugang (inkl. Speichern des neuen Geheimnisses).</summary>
    public sealed class KnockReport
    {
        public string Key = "";
        public string Name = "";
        public KnockOutcome Outcome = KnockOutcome.Error;
        public string Message = "";
        /// <summary>Nicht leer, wenn ein neues Geheimnis NICHT gespeichert werden konnte.</summary>
        public string SaveError = "";
        public string PreviousOutcome = "";

        public bool IsSuccess => string.IsNullOrEmpty(SaveError) && StatusInfo.IsSuccess(Outcome);

        public bool NewIp => Outcome == KnockOutcome.NewSecret && string.IsNullOrEmpty(SaveError);

        public string StatusText => StatusInfo.PlainText(Outcome, Message, SaveError);

        public StatusKind Kind => !string.IsNullOrEmpty(SaveError) ? StatusKind.Bad : StatusInfo.KindOf(Outcome);
    }

    /// <summary>Klopft bei Zugaengen an und speichert Ergebnisse. Blockierend - nie im UI-Thread aufrufen.</summary>
    public static class KnockRunner
    {
        public static KnockReport KnockOne(AccessEntry entry)
        {
            var rep = new KnockReport
            {
                Key = entry.Key(),
                Name = entry.Name,
                PreviousOutcome = entry.LastOutcome
            };
            byte[] secret = null;
            try
            {
                secret = SecretProtector.Unprotect(entry.SecretProtected, DataProtectionScope.CurrentUser);
            }
            catch
            {
                secret = null;
            }
            if (secret == null || secret.Length != Protocol.SecretLength)
            {
                if (secret != null) Array.Clear(secret, 0, secret.Length);
                rep.Outcome = KnockOutcome.Error;
                rep.Message = I18n.T("Secret unreadable (different Windows user or corrupted entry). Please re-import the access entry.",
                                     "Geheimnis nicht lesbar (anderer Windows-Benutzer oder Zugang beschädigt). Bitte den Zugang neu importieren.");
                PersistStatus(rep);
                return rep;
            }

            KnockResult res;
            try
            {
                res = KnockClient.Knock(entry.Host, entry.Port, entry.LeaseId, secret);
            }
            catch (Exception ex)
            {
                res = new KnockResult
                {
                    Outcome = KnockOutcome.Error,
                    Message = string.Format(I18n.T("Unexpected error ({0}).", "Unerwarteter Fehler ({0})."), ex.GetType().Name)
                };
            }
            finally
            {
                Array.Clear(secret, 0, secret.Length);
            }

            rep.Outcome = res.Outcome;
            rep.Message = res.Message ?? "";

            if (res.Outcome == KnockOutcome.NewSecret)
            {
                // Neues Geheimnis SOFORT und dauerhaft speichern (vor jeder UI-Aktualisierung).
                try
                {
                    if (res.NewSecret == null || res.NewSecret.Length != Protocol.SecretLength)
                    {
                        throw new InvalidOperationException(I18n.T("Invalid new secret received.", "Ungültiges neues Geheimnis erhalten."));
                    }
                    string prot = SecretProtector.Protect(res.NewSecret, DataProtectionScope.CurrentUser);
                    bool found = false;
                    ClientStore.Update(cfg =>
                    {
                        foreach (AccessEntry e in cfg.Entries)
                        {
                            if (e.Key() == rep.Key)
                            {
                                e.SecretProtected = prot;
                                ApplyStatus(e, rep);
                                found = true;
                            }
                        }
                    });
                    if (!found) rep.Message = I18n.T("Access entry was removed in the meantime.", "Zugang wurde inzwischen entfernt.");
                }
                catch (Exception ex)
                {
                    rep.SaveError = ex.Message;
                }
                finally
                {
                    if (res.NewSecret != null) Array.Clear(res.NewSecret, 0, res.NewSecret.Length);
                }
            }
            else
            {
                PersistStatus(rep);
            }
            return rep;
        }

        private static void ApplyStatus(AccessEntry e, KnockReport rep)
        {
            e.LastStatus = rep.StatusText;
            e.LastOutcome = rep.Outcome.ToString();
            e.LastKnockUtc = DateTime.UtcNow;
        }

        private static void PersistStatus(KnockReport rep)
        {
            try
            {
                ClientStore.Update(cfg =>
                {
                    foreach (AccessEntry e in cfg.Entries)
                    {
                        if (e.Key() == rep.Key) ApplyStatus(e, rep);
                    }
                });
            }
            catch
            {
                // Statusanzeige ist nicht kritisch; das Geheimnis bleibt unberuehrt.
            }
        }

        /// <summary>Klopft bei allen Eintraegen (max. 4 parallel). onDone wird je Zugang aus einem Arbeitsthread gerufen.</summary>
        public static KnockReport[] KnockAll(IList<AccessEntry> entries, Action<KnockReport> onDone)
        {
            var reps = new KnockReport[entries.Count];
            try
            {
                Parallel.For(0, entries.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
                {
                    KnockReport r;
                    try
                    {
                        r = KnockOne(entries[i]);
                    }
                    catch (Exception ex)
                    {
                        r = new KnockReport
                        {
                            Key = entries[i].Key(),
                            Name = entries[i].Name,
                            Outcome = KnockOutcome.Error,
                            Message = string.Format(I18n.T("Unexpected error ({0}).", "Unerwarteter Fehler ({0})."), ex.GetType().Name)
                        };
                    }
                    reps[i] = r;
                    if (onDone != null)
                    {
                        try
                        {
                            onDone(r);
                        }
                        catch
                        {
                        }
                    }
                });
            }
            catch
            {
            }
            return reps;
        }
    }
}
