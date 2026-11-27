using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Serialization;
using Port2FA.Core;

namespace Port2FA.Client
{
    /// <summary>Ein Zugang (Lease) auf einem Port2FA-Server. Das Geheimnis liegt nur DPAPI-geschuetzt vor.</summary>
    public sealed class AccessEntry
    {
        public string Name { get; set; } = "";
        public string Host { get; set; } = "";
        public int Port { get; set; } = Protocol.DefaultServicePort;
        public uint LeaseId { get; set; }
        /// <summary>Base64 der DPAPI-Verschluesselung (CurrentUser).</summary>
        public string SecretProtected { get; set; } = "";
        public string LastStatus { get; set; } = "";
        /// <summary>Name des KnockOutcome-Werts des letzten Klopfens (leer = noch nie).</summary>
        public string LastOutcome { get; set; } = "";
        public DateTime LastKnockUtc { get; set; }

        public string Key()
        {
            return MakeKey(Host, Port, LeaseId);
        }

        public static string MakeKey(string host, int port, uint leaseId)
        {
            return (host ?? "").Trim().ToLowerInvariant() + ":" + port.ToString() + "/" + leaseId.ToString();
        }

        public AccessEntry Clone()
        {
            return (AccessEntry)MemberwiseClone();
        }
    }

    public sealed class ClientSettings
    {
        public bool AutoKnock { get; set; } = true;
        public int IntervalMinutes { get; set; } = 10;
        public bool StartWithWindows { get; set; }
    }

    [XmlRoot("Port2FAClient")]
    public sealed class ClientConfig
    {
        public ClientSettings Settings { get; set; } = new ClientSettings();

        [XmlArray("Zugaenge")]
        [XmlArrayItem("Zugang")]
        public List<AccessEntry> Entries { get; set; } = new List<AccessEntry>();
    }

    /// <summary>
    /// Lesen/Schreiben von %LocalAppData%\Port2FA\Client.xml. Atomar (temp-Datei + Replace) und
    /// ueber einen benannten Mutex gegen gleichzeitige Zugriffe (GUI und /knock) geschuetzt.
    /// Jede Aenderung laeuft als "frisch laden - aendern - speichern" (Update).
    /// </summary>
    public static class ClientStore
    {
        private static readonly object _gate = new object();
        private static XmlSerializer _serializer;

        public static string DirectoryPath
        {
            get
            {
                // PORT2FA_CLIENT_DIR: optionaler Ordner (Tests/portable); sonst %LocalAppData%\Port2FA
                string o = Environment.GetEnvironmentVariable("PORT2FA_CLIENT_DIR");
                if (!string.IsNullOrWhiteSpace(o)) return o;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Port2FA");
            }
        }

        public static string FilePath => Path.Combine(DirectoryPath, "Client.xml");

        private static XmlSerializer Serializer()
        {
            if (_serializer == null) _serializer = new XmlSerializer(typeof(ClientConfig));
            return _serializer;
        }

        /// <summary>Laedt die Konfiguration. problem ist nicht leer, wenn eine defekte Datei gesichert und ersetzt wurde.</summary>
        public static ClientConfig Load(out string problem)
        {
            problem = "";
            lock (_gate)
            {
                using (new StoreLock())
                {
                    return LoadUnlocked(out problem);
                }
            }
        }

        /// <summary>Laedt frisch, wendet die Aenderung an und speichert atomar. Wirft bei Fehlern.</summary>
        public static void Update(Action<ClientConfig> mutation)
        {
            lock (_gate)
            {
                using (new StoreLock())
                {
                    ClientConfig cfg = LoadUnlocked(out _);
                    mutation(cfg);
                    Normalize(cfg);
                    SaveUnlocked(cfg);
                }
            }
        }

        private static ClientConfig LoadUnlocked(out string problem)
        {
            problem = "";
            if (!File.Exists(FilePath)) return new ClientConfig();
            try
            {
                using (var fs = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var cfg = Serializer().Deserialize(fs) as ClientConfig;
                    if (cfg == null) throw new InvalidDataException(I18n.T("Empty configuration.", "Leere Konfiguration."));
                    Normalize(cfg);
                    return cfg;
                }
            }
            catch (IOException)
            {
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch
            {
                string backup = FilePath + ".defekt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try
                {
                    File.Copy(FilePath, backup, true);
                    problem = I18n.T("The configuration file was unreadable and was backed up to: ",
                                     "Die Konfigurationsdatei war unlesbar und wurde gesichert als: ") + backup;
                }
                catch
                {
                    problem = I18n.T("The configuration file was unreadable and could not be backed up.",
                                     "Die Konfigurationsdatei war unlesbar und konnte nicht gesichert werden.");
                }
                return new ClientConfig();
            }
        }

        private static void Normalize(ClientConfig cfg)
        {
            if (cfg.Settings == null) cfg.Settings = new ClientSettings();
            if (cfg.Entries == null) cfg.Entries = new List<AccessEntry>();
            if (cfg.Settings.IntervalMinutes < 1) cfg.Settings.IntervalMinutes = 1;
            if (cfg.Settings.IntervalMinutes > 1440) cfg.Settings.IntervalMinutes = 1440;
            cfg.Entries.RemoveAll(e => e == null);
            foreach (AccessEntry e in cfg.Entries)
            {
                if (e.Name == null) e.Name = "";
                if (e.Host == null) e.Host = "";
                if (e.SecretProtected == null) e.SecretProtected = "";
                if (e.LastStatus == null) e.LastStatus = "";
                if (e.LastOutcome == null) e.LastOutcome = "";
                if (e.LastKnockUtc.Kind == DateTimeKind.Unspecified)
                    e.LastKnockUtc = DateTime.SpecifyKind(e.LastKnockUtc, DateTimeKind.Utc);
            }
        }

        private static void SaveUnlocked(ClientConfig cfg)
        {
            Directory.CreateDirectory(DirectoryPath);
            string tmp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var ws = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
                    using (XmlWriter w = XmlWriter.Create(fs, ws))
                    {
                        Serializer().Serialize(w, cfg);
                    }
                    fs.Flush(true);
                }
                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    try
                    {
                        if (File.Exists(FilePath))
                        {
                            File.Replace(tmp, FilePath, FilePath + ".bak");
                        }
                        else
                        {
                            File.Move(tmp, FilePath);
                        }
                        break;
                    }
                    catch (IOException) when (attempt < 5)
                    {
                        Thread.Sleep(150);
                    }
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(tmp)) File.Delete(tmp);
                }
                catch
                {
                }
                throw;
            }
        }

        /// <summary>Prozessuebergreifende Sperre (benannter Mutex).</summary>
        private sealed class StoreLock : IDisposable
        {
            private readonly Mutex _mutex;
            private bool _held;

            public StoreLock()
            {
                try
                {
                    _mutex = new Mutex(false, @"Global\Port2FA.Client.Store.v1");
                }
                catch (UnauthorizedAccessException)
                {
                    _mutex = new Mutex(false, @"Local\Port2FA.Client.Store.v1");
                }
                try
                {
                    _held = _mutex.WaitOne(15000);
                }
                catch (AbandonedMutexException)
                {
                    _held = true;
                }
                if (!_held)
                {
                    _mutex.Dispose();
                    throw new IOException(I18n.T("Access to the configuration is blocked by another process.",
                                                 "Zugriff auf die Konfiguration ist durch einen anderen Prozess blockiert."));
                }
            }

            public void Dispose()
            {
                if (_held)
                {
                    _held = false;
                    try
                    {
                        _mutex.ReleaseMutex();
                    }
                    catch
                    {
                    }
                }
                _mutex.Dispose();
            }
        }
    }
}
