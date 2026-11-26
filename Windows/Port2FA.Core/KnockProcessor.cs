using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace Port2FA.Core
{
    public class KnockProcessor
    {
        private class RateEntry
        {
            public DateTime WindowStart;
            public int Count;
        }

        private const double RateWindowSeconds = 10;
        private const int RateMaxPackets = 30;
        private const long NonceKeepSeconds = 240;

        private readonly ConfigStore _store;
        private readonly IFirewallApplier _fw;
        private readonly ILog _log;
        private readonly Func<DateTime> _clock;
        private readonly long _startUnix;
        private readonly object _sync = new object();

        private Port2FASettings _settings;
        private List<Lease> _leases = new List<Lease>();
        private string _stamp = "";
        private DateTime _lastStampCheck = DateTime.MinValue;
        private long _lastNoncePrune = 0;

        private readonly Dictionary<string, long> _nonces = new Dictionary<string, long>();
        private readonly Dictionary<string, RateEntry> _rate = new Dictionary<string, RateEntry>();
        private readonly Dictionary<string, DateTime> _logThrottle = new Dictionary<string, DateTime>();

        public bool FirewallDirty { get; set; }

        public KnockProcessor(ConfigStore store, IFirewallApplier firewall, ILog log, Func<DateTime> clock = null)
        {
            _store = store;
            _fw = firewall;
            _log = log;
            _clock = clock ?? (() => DateTime.UtcNow);
            _startUnix = Protocol.UnixSeconds(_clock());
        }

        public Port2FASettings Settings
        {
            get { lock (_sync) return _settings; }
        }

        public List<Lease> LeaseSnapshot()
        {
            lock (_sync) return new List<Lease>(_leases);
        }

        public void Reload(bool force = false)
        {
            lock (_sync) ReloadNoLock(force);
        }

        private void ReloadNoLock(bool force)
        {
            _store.LoadSettings();
            var stamp = _store.GetStamp();
            if (!force && _settings != null && stamp == _stamp) return;
            var s = _store.LoadSettings();
            var err = s.Validate();
            if (err != "")
            {
                _log.Error("Settings.xml ungültig, alte Einstellungen bleiben aktiv: " + err);
                if (_settings == null) throw new InvalidOperationException(err);
            }
            else
            {
                _settings = s;
            }
            _leases = _store.LoadLeases();
            _stamp = stamp;
            ApplyFirewallNoLock();
        }

        public bool ApplyFirewall()
        {
            lock (_sync) return ApplyFirewallNoLock();
        }

        private bool ApplyFirewallNoLock()
        {
            try
            {
                GateRules.SyncAll(_settings, _leases, _fw, _log);
                FirewallDirty = false;
                return true;
            }
            catch (Exception ex)
            {
                FirewallDirty = true;
                _log.Error("Firewall-Regeln konnten nicht gesetzt werden: " + ex.Message);
                return false;
            }
        }

        public byte[] Process(byte[] data, IPAddress source)
        {
            lock (_sync)
            {
                try { return ProcessNoLock(data, source); }
                catch (Exception ex)
                {
                    _log.Error("Fehler bei der Paketverarbeitung: " + ex.Message);
                    return null;
                }
            }
        }

        private byte[] ProcessNoLock(byte[] data, IPAddress source)
        {
            if (!Protocol.HasRequestShape(data)) return null;
            if (!IpNormalizer.TryNormalize(source, out var src)) return null;
            if (!AllowRate(src)) return null;

            if (_settings == null || (_clock() - _lastStampCheck).TotalMilliseconds > 1000)
            {
                _lastStampCheck = _clock();
                ReloadNoLock(false);
            }

            uint id = Protocol.PeekLeaseId(data);
            var lease = FindLease(id);
            if (lease == null)
            {
                Throttled(src, "unbekannt", "Paket von " + src + " mit unbekannter Lease-Id " + id);
                return null;
            }

            byte[] key = null;
            bool usedPending = false;
            KnockRequest req = null;

            var cur = lease.GetSecret();
            if (cur != null && Protocol.VerifyRequest(data, cur, out req))
            {
                key = cur;
            }
            else if (lease.HasPending)
            {
                var pend = lease.GetPendingSecret();
                if (pend != null && Protocol.VerifyRequest(data, pend, out req))
                {
                    key = pend;
                    usedPending = true;
                }
            }
            if (key == null)
            {
                Throttled(src, "tag", "Ungültiges Paket von " + src + " für Lease " + id + " (Schlüssel falsch).");
                return null;
            }

            long nowUnix = Protocol.UnixSeconds(_clock());
            if (Math.Abs(nowUnix - req.Timestamp) > Protocol.MaxClockSkewSeconds || req.Timestamp < _startUnix)
                return Protocol.BuildResponse(ResponseStatus.ClockSkew, req.Nonce, nowUnix, key, null);
            if (!RememberNonce(id, req.Nonce, nowUnix)) return null;

            if (!lease.Enabled)
                return Protocol.BuildResponse(ResponseStatus.Disabled, req.Nonce, nowUnix, key, null);

            bool ipChanged = false;
            string oldIp = "";
            bool redeliver = false;
            byte[] newSecret = null;
            bool found = false;
            var nowUtc = _clock();

            var updated = _store.MutateLeases(list =>
            {
                var l = list.FirstOrDefault(x => x.Id == id);
                if (l == null) return false;
                found = true;
                bool changed = false;

                if (usedPending && l.HasPending)
                {
                    l.SetSecret(l.GetPendingSecret());
                    l.PendingSecretProtected = "";
                    changed = true;
                }

                if (l.Ip != src)
                {
                    oldIp = l.Ip;
                    l.Ip = src;
                    l.IpChangeCount += 1;
                    ipChanged = true;
                    changed = true;
                    if (!l.HasPending) l.SetPendingSecret(Protocol.NewSecret());
                }
                else if (l.HasPending)
                {
                    redeliver = true;
                }

                l.KnockCount += 1;
                if ((nowUtc - l.LastSeenUtc).TotalSeconds > 60) changed = true;
                l.LastSeenUtc = nowUtc;

                if (l.HasPending) newSecret = l.GetPendingSecret();
                return changed;
            });

            if (!found) return null;
            _leases = updated;
            _stamp = _store.StampAfterWrite;
            if (_stamp == "") _stamp = _store.GetStamp();

            if (ipChanged)
            {
                _log.Info("Lease " + id + " (" + lease.Name + "): " + (oldIp == "" ? "(keine)" : oldIp) + " -> " + src + " freigeschaltet.");
                if (!ApplyFirewallNoLock()) return null;
            }
            else if (redeliver)
            {
                _log.Info("Lease " + id + " (" + lease.Name + "): neues Geheimnis erneut ausgeliefert.");
            }

            if (newSecret != null)
                return Protocol.BuildResponse(ResponseStatus.NewSecret, req.Nonce, nowUnix, key, newSecret);
            return Protocol.BuildResponse(ResponseStatus.Ok, req.Nonce, nowUnix, key, null);
        }

        private Lease FindLease(uint id)
        {
            foreach (var l in _leases)
                if (l.Id == id) return l;
            return null;
        }

        private bool RememberNonce(uint id, byte[] nonce, long nowUnix)
        {
            if (nowUnix - _lastNoncePrune > 30 || _nonces.Count > 20000)
            {
                _lastNoncePrune = nowUnix;
                var dead = new List<string>();
                foreach (var kv in _nonces)
                    if (kv.Value < nowUnix) dead.Add(kv.Key);
                foreach (var k in dead) _nonces.Remove(k);
                if (_nonces.Count > 20000) _nonces.Clear();
            }
            var key = id + ":" + Protocol.ToHex(nonce);
            if (_nonces.TryGetValue(key, out long exp) && exp >= nowUnix) return false;
            _nonces[key] = nowUnix + NonceKeepSeconds;
            return true;
        }

        private bool AllowRate(string src)
        {
            var now = _clock();
            if (_rate.Count > 10000)
            {
                var dead = new List<string>();
                foreach (var kv in _rate)
                    if ((now - kv.Value.WindowStart).TotalSeconds >= RateWindowSeconds) dead.Add(kv.Key);
                foreach (var k in dead) _rate.Remove(k);
                if (_rate.Count > 10000) _rate.Clear();
            }
            if (!_rate.TryGetValue(src, out var e) || (now - e.WindowStart).TotalSeconds >= RateWindowSeconds)
            {
                e = new RateEntry { WindowStart = now, Count = 0 };
                _rate[src] = e;
            }
            e.Count += 1;
            return e.Count <= RateMaxPackets;
        }

        private void Throttled(string src, string kind, string message)
        {
            var key = src + "|" + kind;
            var now = _clock();
            if (_logThrottle.TryGetValue(key, out var last) && (now - last).TotalSeconds < 60) return;
            if (_logThrottle.Count > 5000) _logThrottle.Clear();
            _logThrottle[key] = now;
            _log.Warn(message);
        }
    }
}
