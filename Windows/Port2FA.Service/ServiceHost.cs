using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Port2FA.Core;

namespace Port2FA.Service
{
    /// <summary>Gemeinsame Start/Stop-Logik für Windows-Dienst und Konsolenmodus.</summary>
    public class ServiceHost
    {
        private readonly ConfigStore _store;
        private readonly IFirewallApplier _fw;
        private readonly ILog _log;
        private KnockProcessor _processor;
        private UdpKnockServer _server;
        private Timer _timer;
        private int _busy;

        public ServiceHost(ConfigStore store, IFirewallApplier firewall, ILog log)
        {
            _store = store;
            _fw = firewall;
            _log = log;
        }

        public void Start()
        {
            _processor = new KnockProcessor(_store, _fw, _log);
            _processor.Reload(true);
            var s = _processor.Settings;
            _log.Info("Port2FA gestartet. Daten: " + _store.Directory + ". Gates: " +
                      string.Join("; ", s.Gates.Select(g => g.Name + " (" + g.Protocol + " " + g.Ports + ")")));

            if (_fw is WindowsFirewall wf)
            {
                try
                {
                    foreach (var w in wf.ProfileWarnings())
                        _log.Warn("Firewall: " + w);
                    foreach (var r in wf.FindExposingRules(s.Gates))
                        _log.Warn("Diese Windows-Firewall-Regel gibt geschützte Ports für ALLE Adressen frei und umgeht Port2FA: " + r);
                }
                catch (Exception ex)
                {
                    _log.Warn("Firewall-Prüfung nicht möglich: " + ex.Message);
                }
            }

            _server = new UdpKnockServer(_processor, _log);
            _server.Start(s.ServicePort);
            _timer = new Timer(Tick, null, 2000, 2000);
        }

        public void Stop()
        {
            _timer?.Dispose();
            _timer = null;
            _server?.Stop();
            _log.Info("Port2FA beendet. Die Firewall-Regeln bleiben bestehen (geschlossen = sicher).");
        }

        private void Tick(object state)
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            try
            {
                _processor.Reload();
                if (_processor.FirewallDirty) _processor.ApplyFirewall();
                int want = _processor.Settings.ServicePort;
                if (_server != null && _server.Port != want)
                {
                    _log.Info("ServicePort geändert auf " + want + ", Listener wird neu gestartet.");
                    _server.Start(want);
                    _processor.ApplyFirewall();
                }
            }
            catch (Exception ex)
            {
                _log.Error("Konfigurationsabgleich: " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }
    }

    /// <summary>Trockenlauf-Firewall für den Konsolenmodus: zeigt Änderungen an, ändert die echte Firewall nicht.</summary>
    public class TraceFirewall : IFirewallApplier
    {
        private readonly MemoryFirewall _inner = new MemoryFirewall();
        private readonly ILog _log;

        public TraceFirewall(ILog log) => _log = log;

        public void ApplyRule(string name, string ports, string protocol, string remoteAddresses, string description)
        {
            bool same = _inner.Rules.TryGetValue(name, out var old) &&
                        old.Ports == ports && old.Protocol == protocol && old.RemoteAddresses == remoteAddresses;
            _inner.ApplyRule(name, ports, protocol, remoteAddresses, description);
            if (!same) _log.Info("[Trockenlauf] Regel " + name + ": " + protocol + " " + ports + " <- " + remoteAddresses);
        }

        public void RemoveRule(string name)
        {
            _inner.RemoveRule(name);
            _log.Info("[Trockenlauf] Regel entfernt: " + name);
        }

        public List<string> ListManagedRuleNames() => _inner.ListManagedRuleNames();
    }
}
