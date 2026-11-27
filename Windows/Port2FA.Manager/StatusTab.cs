using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.ServiceProcess;
using System.Text;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    /// <summary>Tab "Status &amp; Prüfung": Dienststatus, Firewall-Regeln und Firewall-Prüfung.</summary>
    public partial class StatusTab : UserControl
    {
        private const string ServiceName = "Port2FAService";
        private const int ErrorServiceNotFound = 1060;

        private sealed class ServiceState
        {
            public bool Installed;
            public ServiceControllerStatus Status;
        }

        private ConfigStore _store;
        private bool _serviceBusy;
        private bool _loaded;
        private ServiceState _lastServiceState;
        private int _lastRulesCount = -1;

        public StatusTab()
        {
            InitializeComponent();
        }

        public StatusTab(ConfigStore store) : this()
        {
            Init(store);
        }

        public void Init(ConfigStore store)
        {
            _store = store;
        }

        public void ApplyLanguage()
        {
            grpService.Text = I18n.T("Service", "Dienst");
            lblServiceCaption.Text = I18n.T("Service \"Port2FAService\":", "Dienst \"Port2FAService\":");
            btnStart.Text = I18n.T("Start", "Starten");
            btnStop.Text = I18n.T("Stop", "Beenden");
            grpRules.Text = I18n.T("Existing Firewall Rules (Prefix \"!Port2FA_\")", "Vorhandene Firewall-Regeln (Präfix \"!Port2FA_\")");
            btnRules.Text = I18n.T("Refresh Rules", "Regeln aktualisieren");
            grpCheck.Text = I18n.T("Check", "Prüfung");
            btnCheck.Text = I18n.T("Check Firewall", "Firewall prüfen");

            if (_lastServiceState != null)
            {
                ApplyService(_lastServiceState);
            }
            else if (!_serviceBusy)
            {
                lblServiceStatus.Text = I18n.T("checking …", "wird ermittelt …");
            }

            if (_lastRulesCount >= 0)
            {
                lblRulesInfo.Text = FormatRulesInfo(_lastRulesCount);
            }
        }

        private static string FormatRulesInfo(int count)
        {
            return count == 0
                ? I18n.T("No Port2FA rules found (the service creates them on startup).", "Keine Port2FA-Regeln vorhanden (der Dienst legt sie beim Start an).")
                : I18n.T(count + (count == 1 ? " rule" : " rules"), count + " Regel(n)");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            ApplyLanguage();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            if (_store == null) return;
            if (Visible)
            {
                if (!_loaded)
                {
                    _loaded = true;
                    RefreshRules();
                }
                RefreshService(false);
                tmrService.Start();
            }
            else
            {
                tmrService.Stop();
            }
        }

        // ---------- Ereignisse ----------

        private void btnStart_Click(object sender, EventArgs e)
        {
            ChangeService(true);
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            ChangeService(false);
        }

        private void btnRules_Click(object sender, EventArgs e)
        {
            RefreshRules();
        }

        private void btnCheck_Click(object sender, EventArgs e)
        {
            CheckFirewall();
        }

        private void tmrService_Tick(object sender, EventArgs e)
        {
            RefreshService(false);
        }

        // ---------- Dienst ----------

        private static ServiceState QueryService()
        {
            try
            {
                using (var sc = new ServiceController(ServiceName))
                {
                    return new ServiceState { Installed = true, Status = sc.Status };
                }
            }
            catch (InvalidOperationException ex)
            {
                var w32 = ex.InnerException as Win32Exception;
                if (w32 != null && w32.NativeErrorCode == ErrorServiceNotFound)
                {
                    return new ServiceState { Installed = false };
                }
                throw;
            }
        }

        private static string StatusText(ServiceControllerStatus st)
        {
            switch (st)
            {
                case ServiceControllerStatus.Running: return I18n.T("running", "läuft");
                case ServiceControllerStatus.Stopped: return I18n.T("stopped", "beendet");
                case ServiceControllerStatus.StartPending: return I18n.T("starting …", "wird gestartet …");
                case ServiceControllerStatus.StopPending: return I18n.T("stopping …", "wird beendet …");
                case ServiceControllerStatus.Paused: return I18n.T("paused", "angehalten");
                case ServiceControllerStatus.PausePending: return I18n.T("pausing …", "wird angehalten …");
                case ServiceControllerStatus.ContinuePending: return I18n.T("resuming …", "wird fortgesetzt …");
                default: return st.ToString();
            }
        }

        private void ApplyService(ServiceState state)
        {
            _lastServiceState = state;
            if (!state.Installed)
            {
                lblServiceStatus.Text = I18n.T("not installed", "nicht installiert");
                lblServiceStatus.ForeColor = Color.Firebrick;
            }
            else
            {
                lblServiceStatus.Text = StatusText(state.Status);
                lblServiceStatus.ForeColor = state.Status == ServiceControllerStatus.Running ? Color.ForestGreen : SystemColors.ControlText;
            }
            btnStart.Enabled = state.Installed && state.Status == ServiceControllerStatus.Stopped;
            btnStop.Enabled = state.Installed && state.Status == ServiceControllerStatus.Running;
        }

        private void RefreshService(bool showErrors)
        {
            if (_serviceBusy) return;
            _serviceBusy = true;
            UiHelpers.RunAsync<ServiceState>(this, QueryService, (state, ex) =>
            {
                _serviceBusy = false;
                if (ex != null)
                {
                    _lastServiceState = null;
                    lblServiceStatus.Text = I18n.T("Status unreadable: ", "Status nicht lesbar: ") + ex.Message;
                    lblServiceStatus.ForeColor = Color.Firebrick;
                    btnStart.Enabled = false;
                    btnStop.Enabled = false;
                    if (showErrors) UiHelpers.ShowError(this, I18n.T("Could not determine service status:", "Der Dienststatus konnte nicht ermittelt werden:"), ex);
                }
                else
                {
                    ApplyService(state);
                }
            });
        }

        private void ChangeService(bool start)
        {
            if (_serviceBusy) return;
            _serviceBusy = true;
            btnStart.Enabled = false;
            btnStop.Enabled = false;
            lblServiceStatus.ForeColor = SystemColors.ControlText;
            lblServiceStatus.Text = start ? I18n.T("starting …", "wird gestartet …") : I18n.T("stopping …", "wird beendet …");
            UiHelpers.RunAsync<ServiceState>(this,
                () =>
                {
                    using (var sc = new ServiceController(ServiceName))
                    {
                        if (start)
                        {
                            sc.Start();
                            sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
                        }
                        else
                        {
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                        }
                    }
                    return QueryService();
                },
                (state, ex) =>
                {
                    _serviceBusy = false;
                    if (ex != null)
                    {
                        UiHelpers.ShowError(this, start
                            ? I18n.T("Could not start the service:", "Der Dienst konnte nicht gestartet werden:")
                            : I18n.T("Could not stop the service:", "Der Dienst konnte nicht beendet werden:"), ex);
                        RefreshService(false);
                    }
                    else
                    {
                        ApplyService(state);
                    }
                });
        }

        // ---------- Firewall ----------

        private void RefreshRules()
        {
            btnRules.Enabled = false;
            lblRulesInfo.Text = I18n.T("reading …", "wird gelesen …");
            UiHelpers.RunAsync<List<string>>(this,
                () =>
                {
                    List<string> names = new WindowsFirewall().ListManagedRuleNames();
                    names.Sort(StringComparer.OrdinalIgnoreCase);
                    return names;
                },
                (names, ex) =>
                {
                    btnRules.Enabled = true;
                    lstRules.Items.Clear();
                    if (ex != null)
                    {
                        _lastRulesCount = -1;
                        lblRulesInfo.Text = I18n.T("Error reading rules.", "Fehler beim Lesen der Regeln.");
                        UiHelpers.ShowError(this, I18n.T("Could not read firewall rules:", "Die Firewall-Regeln konnten nicht gelesen werden:"), ex);
                        return;
                    }
                    foreach (string n in names)
                    {
                        lstRules.Items.Add(n);
                    }
                    _lastRulesCount = names.Count;
                    lblRulesInfo.Text = FormatRulesInfo(names.Count);
                });
        }

        private void CheckFirewall()
        {
            if (_store == null) return;
            btnCheck.Enabled = false;
            txtResult.Text = I18n.T("Checking …", "Prüfung läuft …");
            UiHelpers.RunAsync<string>(this,
                () =>
                {
                    Port2FASettings settings = _store.LoadSettings();
                    var fw = new WindowsFirewall();
                    List<string> warnings = fw.ProfileWarnings();
                    List<string> exposing = fw.FindExposingRules(settings.Gates);
                    var sb = new StringBuilder();
                    sb.AppendLine(I18n.T("Firewall Profiles:", "Firewall-Profile:"));
                    if (warnings.Count == 0) sb.AppendLine(I18n.T("  No issues found.", "  Keine Probleme gefunden."));
                    foreach (string w in warnings)
                    {
                        sb.AppendLine("  ! " + w);
                    }
                    sb.AppendLine();
                    sb.AppendLine(I18n.T("Third-party rules keeping gate ports open to all addresses:", "Fremde Regeln, die Gate-Ports für alle Adressen offen halten:"));
                    if (exposing.Count == 0) sb.AppendLine(I18n.T("  No issues found.", "  Keine Probleme gefunden."));
                    foreach (string r in exposing)
                    {
                        sb.AppendLine("  ! " + r);
                    }
                    if (exposing.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine(I18n.T(
                            "Disable these rules or restrict them to specific addresses, otherwise Port2FA will not protect those ports.",
                            "Diese Regeln deaktivieren oder auf bestimmte Adressen einschränken, sonst schützt Port2FA die genannten Ports nicht."));
                    }
                    return sb.ToString();
                },
                (text, ex) =>
                {
                    btnCheck.Enabled = true;
                    if (ex != null)
                    {
                        txtResult.Text = I18n.T("Check error: ", "Fehler bei der Prüfung: ") + ex.Message;
                        UiHelpers.ShowError(this, I18n.T("Could not check the firewall:", "Die Firewall konnte nicht geprüft werden:"), ex);
                    }
                    else
                    {
                        txtResult.Text = text;
                    }
                });
        }
    }
}
