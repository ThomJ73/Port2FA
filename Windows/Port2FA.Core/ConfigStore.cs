using System;
using System.Collections.Generic;
using System.IO;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Serialization;

namespace Port2FA.Core
{
    /// <summary>
    /// Liest und schreibt Settings.xml und Leases.xml unter einem prozessübergreifenden Mutex.
    /// </summary>
    public class ConfigStore : IDisposable
    {
        private readonly string _dir;
        private readonly Mutex _mutex;
        private readonly XmlSerializer _settingsXml = new XmlSerializer(typeof(Port2FASettings));
        private readonly XmlSerializer _leasesXml = new XmlSerializer(typeof(LeaseDb));

        public string StampAfterWrite { get; set; } = "";

        public static string DefaultDirectory() =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Port2FA");

        public ConfigStore(string directory = null, bool secureAcl = true)
        {
            _dir = string.IsNullOrEmpty(directory) ? DefaultDirectory() : directory;
            System.IO.Directory.CreateDirectory(_dir);
            if (secureAcl) SecureDirectory(_dir);
            var name = "Port2FA_" + HashOf(_dir.ToLowerInvariant());
            try
            {
                _mutex = new Mutex(false, "Global\\" + name);
            }
            catch (UnauthorizedAccessException)
            {
                _mutex = new Mutex(false, "Local\\" + name);
            }
        }

        public string Directory => _dir;
        public string SettingsPath => Path.Combine(_dir, "Settings.xml");
        public string LeasesPath => Path.Combine(_dir, "Leases.xml");

        private static string HashOf(string s)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                return BitConverter.ToString(h, 0, 8).Replace("-", "");
            }
        }

        public static bool SecureDirectory(string path)
        {
            try
            {
                var di = new DirectoryInfo(path);
                var sec = new DirectorySecurity();
                sec.SetAccessRuleProtection(true, false);
                var flags = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
                sec.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                    FileSystemRights.FullControl, flags, PropagationFlags.None, AccessControlType.Allow));
                sec.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                    FileSystemRights.FullControl, flags, PropagationFlags.None, AccessControlType.Allow));
                di.SetAccessControl(sec);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private T WithLock<T>(Func<T> f)
        {
            bool got = false;
            try
            {
                try { got = _mutex.WaitOne(15000); }
                catch (AbandonedMutexException) { got = true; }
                if (!got) throw new TimeoutException("Konfigurationsdateien sind gesperrt.");
                return f();
            }
            finally
            {
                if (got)
                {
                    try { _mutex.ReleaseMutex(); } catch { }
                }
            }
        }

        public string GetStamp() => Stamp(SettingsPath) + "|" + Stamp(LeasesPath);

        private static string Stamp(string path)
        {
            try
            {
                var fi = new FileInfo(path);
                if (!fi.Exists) return "-";
                return fi.LastWriteTimeUtc.Ticks + ":" + fi.Length;
            }
            catch
            {
                return "?";
            }
        }

        private static void BackupLegacyFile(string path)
        {
            try
            {
                var bak = path + ".v1." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".bak";
                File.Copy(path, bak, true);
            }
            catch { }
        }

        private static Port2FASettings TryMigrateLegacySettings(string path)
        {
            var s = Port2FASettings.CreateDefault();
            try
            {
                var doc = new XmlDocument { XmlResolver = null };
                using (var xr = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                    doc.Load(xr);
                var spNode = doc.SelectSingleNode("/DocumentElement/Settings/ServicePort");
                if (spNode != null && int.TryParse(spNode.InnerText.Trim(), out int sp) && sp >= 1 && sp <= 65535)
                    s.ServicePort = sp;
                var mpNode = doc.SelectSingleNode("/DocumentElement/Settings/ManagedPort");
                if (mpNode != null && PortSpec.IsValid(mpNode.InnerText.Trim()))
                    s.Gates[0].Ports = PortSpec.Normalize(mpNode.InnerText.Trim());
            }
            catch { }
            return s;
        }

        private Port2FASettings ReadSettingsNoLock()
        {
            if (!File.Exists(SettingsPath))
            {
                var d = Port2FASettings.CreateDefault();
                WriteAtomic(SettingsPath, fs => _settingsXml.Serialize(fs, d));
                return d;
            }
            try
            {
                using (var fs = new FileStream(SettingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var xr = XmlReader.Create(fs, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                {
                    return (Port2FASettings)_settingsXml.Deserialize(xr);
                }
            }
            catch (InvalidOperationException)
            {
                var migrated = TryMigrateLegacySettings(SettingsPath);
                BackupLegacyFile(SettingsPath);
                WriteAtomic(SettingsPath, fs => _settingsXml.Serialize(fs, migrated));
                return migrated;
            }
        }

        private List<Lease> ReadLeasesNoLock()
        {
            if (!File.Exists(LeasesPath)) return new List<Lease>();
            try
            {
                using (var fs = new FileStream(LeasesPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var xr = XmlReader.Create(fs, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                {
                    var db = (LeaseDb)_leasesXml.Deserialize(xr);
                    return db.Leases ?? new List<Lease>();
                }
            }
            catch (InvalidOperationException)
            {
                BackupLegacyFile(LeasesPath);
                var empty = new LeaseDb();
                WriteAtomic(LeasesPath, fs => _leasesXml.Serialize(fs, empty));
                return empty.Leases;
            }
        }

        public Port2FASettings LoadSettings() => WithLock(ReadSettingsNoLock);
        public List<Lease> LoadLeases() => WithLock(ReadLeasesNoLock);

        private static void WriteAtomic(string path, Action<FileStream> writer)
        {
            var tmp = path + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                writer(fs);
                fs.Flush(true);
            }
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        public List<Lease> MutateLeases(Func<List<Lease>, bool> action) => WithLock(() =>
        {
            var list = ReadLeasesNoLock();
            if (action(list))
            {
                var db = new LeaseDb { Leases = list };
                WriteAtomic(LeasesPath, fs => _leasesXml.Serialize(fs, db));
                StampAfterWrite = GetStamp();
            }
            return list;
        });

        public Port2FASettings MutateSettings(Func<Port2FASettings, bool> action) => WithLock(() =>
        {
            var s = ReadSettingsNoLock();
            if (action(s))
            {
                var err = s.Validate();
                if (err != "") throw new InvalidOperationException(err);
                WriteAtomic(SettingsPath, fs => _settingsXml.Serialize(fs, s));
                StampAfterWrite = GetStamp();
            }
            return s;
        });

        public void Dispose() => _mutex.Dispose();
    }
}
