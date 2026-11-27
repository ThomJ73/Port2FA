using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    /// <summary>Tab "Gates &amp; Server": Dienstport, öffentlicher Servername und Gate-Liste.</summary>
    public partial class SettingsTab : UserControl
    {
        private enum StatusKind { None, Loaded, Saved, LoadError }

        private ConfigStore _store;
        private StatusKind _statusKind = StatusKind.None;
        private DateTime _savedTime;
        private string _statusError;

        public SettingsTab()
        {
            InitializeComponent();
        }

        public SettingsTab(ConfigStore store) : this()
        {
            Init(store);
        }

        public void Init(ConfigStore store)
        {
            _store = store;
        }

        public void ApplyLanguage()
        {
            lblPort.Text = I18n.T("Service Port (UDP):", "Dienstport (UDP):");
            lblHost.Text = I18n.T("Public Server Name / IP (PublicHost):", "Öffentlicher Servername / IP (PublicHost):");
            btnAdd.Text = I18n.T("Add Gate", "Gate hinzufügen");
            btnRemove.Text = I18n.T("Remove Gate", "Gate entfernen");
            btnSave.Text = I18n.T("Save", "Speichern");
            btnDiscard.Text = I18n.T("Discard / Reload", "Verwerfen / Neu laden");
            colName.HeaderText = "Name";
            colPorts.HeaderText = I18n.T("Ports (e.g. 80,443,8000-8100)", "Ports (z. B. 80,443,8000-8100)");
            colProtocol.HeaderText = I18n.T("Protocol", "Protokoll");
            colAlwaysAllow.HeaderText = I18n.T("Always Allow (e.g. LocalSubnet; empty = leases only)", "Immer erlaubt (z. B. LocalSubnet; leer = nur Freischaltungen)");
            lblHelp.Text = I18n.T(
                "A gate is a named port group (e.g. RDP = 3389, Web = 443). Each gate gets its own firewall rule; its ports stay closed until an access with its IP is unlocked. Ports e.g. \"80,443,8000-8100\". For both TCP and UDP, create two gates. \"Always Allow\" specifies addresses permitted without unlocking (e.g. LocalSubnet); empty = nobody except active leases. B2B web protection: create a gate with port 443 and an access for each partner. Note: Service port and server name are embedded in provisioning links; after changing them, existing clients must be re-provisioned.",
                "Ein Gate ist eine benannte Port-Gruppe (z. B. RDP = 3389, Web = 443). Jedes Gate bekommt eine eigene Firewall-Regel; seine Ports bleiben geschlossen, bis ein Zugang mit seiner IP freigeschaltet ist. Ports z. B. \"80,443,8000-8100\". Für TCP und UDP bitte zwei Gates anlegen. \"Immer erlaubt\" nennt Adressen, die ohne Freischaltung durchkommen (z. B. LocalSubnet); leer = niemand außer Freischaltungen. B2B-Web-Absicherung: ein Gate mit Port 443 anlegen und für jeden Partner einen Zugang erstellen. Hinweis: Dienstport und Servername stehen in den Bereitstellungs-Links; nach einer Änderung müssen bestehende Clients neu bereitgestellt werden.");
            RefreshStatusText();
        }

        private void RefreshStatusText()
        {
            switch (_statusKind)
            {
                case StatusKind.Loaded:
                    SetStatus(I18n.T("Settings loaded.", "Einstellungen geladen."), false);
                    break;
                case StatusKind.Saved:
                    string ts = _savedTime.ToString("HH:mm:ss");
                    SetStatus(I18n.T(
                        "Saved at " + ts + ". The service applies changes automatically (~2 s).",
                        "Gespeichert um " + ts + ". Der Dienst übernimmt die Änderungen automatisch (ca. 2 s)."), false);
                    break;
                case StatusKind.LoadError:
                    SetStatus(I18n.T("Could not read settings: ", "Einstellungen konnten nicht gelesen werden: ") + _statusError, true);
                    break;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            UiHelpers.EnableDoubleBuffering(dgvGates);
            ApplyLanguage();
        }

        // ---------- Ereignisse ----------

        private void btnAdd_Click(object sender, EventArgs e)
        {
            AddGate();
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            RemoveGate();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            SaveSettings();
        }

        private void btnDiscard_Click(object sender, EventArgs e)
        {
            Reload();
        }

        private void dgvGates_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void SettingsTab_SizeChanged(object sender, EventArgs e)
        {
            // Hilfetext umbrechen, wenn sich die Breite ändert
            if (lblHelp != null)
            {
                lblHelp.MaximumSize = new Size(Math.Max(200, this.ClientSize.Width - 12), 0);
            }
        }

        // ---------- Logik ----------

        /// <summary>Lädt die gespeicherten Einstellungen in die Oberfläche (verwirft Änderungen).</summary>
        public void Reload()
        {
            if (_store == null) return;
            try
            {
                ShowSettings(_store.LoadSettings());
                _statusKind = StatusKind.Loaded;
                _statusError = null;
                RefreshStatusText();
            }
            catch (Exception ex)
            {
                _statusKind = StatusKind.LoadError;
                _statusError = ex.Message;
                RefreshStatusText();
                UiHelpers.ShowError(this, I18n.T("The settings could not be read:", "Die Einstellungen konnten nicht gelesen werden:"), ex);
            }
        }

        private void ShowSettings(Port2FASettings s)
        {
            nudPort.Value = Math.Max((int)nudPort.Minimum, Math.Min((int)nudPort.Maximum, s.ServicePort));
            txtHost.Text = s.PublicHost ?? "";
            dgvGates.Rows.Clear();
            foreach (Gate g in s.Gates)
            {
                dgvGates.Rows.Add(g.Name, g.Ports, string.Equals(g.Protocol, "UDP", StringComparison.OrdinalIgnoreCase) ? "UDP" : "TCP", g.AlwaysAllow);
            }
        }

        private void SetStatus(string text, bool isError)
        {
            lblStatus.ForeColor = isError ? Color.Firebrick : SystemColors.GrayText;
            lblStatus.Text = text;
        }

        private void AddGate()
        {
            dgvGates.EndEdit();
            int idx = dgvGates.Rows.Add("", "", "TCP", "LocalSubnet");
            dgvGates.ClearSelection();
            dgvGates.CurrentCell = dgvGates.Rows[idx].Cells[0];
            dgvGates.Rows[idx].Selected = true;
            dgvGates.BeginEdit(true);
        }

        private void RemoveGate()
        {
            if (dgvGates.SelectedRows.Count == 0) return;
            dgvGates.EndEdit();
            DataGridViewRow row = dgvGates.SelectedRows[0];
            string name = Convert.ToString(row.Cells[0].Value);
            if (!UiHelpers.Confirm(this, I18n.T(
                "Remove gate '" + name + "' from the list?" + Environment.NewLine + Environment.NewLine + "The change takes effect only after clicking 'Save'.",
                "Gate '" + name + "' aus der Liste entfernen?" + Environment.NewLine + Environment.NewLine + "Die Änderung gilt erst nach 'Speichern'."))) return;
            dgvGates.Rows.Remove(row);
        }

        private static string CellText(DataGridViewRow row, int index)
        {
            return (Convert.ToString(row.Cells[index].Value) ?? "").Trim();
        }

        /// <summary>Komma-Liste ohne Leerraum und leere Einträge.</summary>
        private static string CleanList(string text)
        {
            var parts = new List<string>();
            foreach (string p in text.Split(','))
            {
                if (p.Trim().Length > 0) parts.Add(p.Trim());
            }
            return string.Join(",", parts);
        }

        private void SaveSettings()
        {
            if (_store == null) return;
            try
            {
                dgvGates.EndEdit();
                var candidate = new Port2FASettings
                {
                    ServicePort = (int)nudPort.Value,
                    PublicHost = txtHost.Text.Trim()
                };
                foreach (DataGridViewRow row in dgvGates.Rows)
                {
                    var g = new Gate
                    {
                        Name = CellText(row, 0),
                        Ports = CellText(row, 1),
                        Protocol = CellText(row, 2),
                        AlwaysAllow = CleanList(CellText(row, 3))
                    };
                    try
                    {
                        g.Ports = PortSpec.Normalize(g.Ports);
                    }
                    catch (FormatException)
                    {
                        UiHelpers.ShowWarning(this, I18n.T(
                            "Invalid ports in gate '" + g.Name + "': " + g.Ports + Environment.NewLine + Environment.NewLine + "Allowed formats are e.g. 3389 or 80,443,8000-8100.",
                            "Ungültige Ports im Gate '" + g.Name + "': " + g.Ports + Environment.NewLine + Environment.NewLine + "Erlaubt sind z. B. 3389 oder 80,443,8000-8100."));
                        return;
                    }
                    candidate.Gates.Add(g);
                }

                string err = candidate.Validate();
                if (err != "")
                {
                    UiHelpers.ShowWarning(this, I18n.T(
                        "The settings are invalid and were not saved:",
                        "Die Einstellungen sind ungültig und wurden nicht gespeichert:") + Environment.NewLine + Environment.NewLine + err);
                    return;
                }

                Port2FASettings saved = _store.MutateSettings(s =>
                {
                    s.ServicePort = candidate.ServicePort;
                    s.PublicHost = candidate.PublicHost;
                    s.Gates = candidate.Gates;
                    return true;
                });
                ShowSettings(saved);
                _statusKind = StatusKind.Saved;
                _savedTime = DateTime.Now;
                _statusError = null;
                RefreshStatusText();
            }
            catch (InvalidOperationException ex)
            {
                UiHelpers.ShowWarning(this, I18n.T(
                    "The settings are invalid and were not saved:",
                    "Die Einstellungen sind ungültig und wurden nicht gespeichert:") + Environment.NewLine + Environment.NewLine + ex.Message);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("The settings could not be saved:", "Die Einstellungen konnten nicht gespeichert werden:"), ex);
            }
        }
    }
}
