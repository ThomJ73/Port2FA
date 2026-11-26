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
        private ConfigStore _store;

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

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            UiHelpers.EnableDoubleBuffering(dgvGates);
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
                SetStatus("Einstellungen geladen.", false);
            }
            catch (Exception ex)
            {
                SetStatus("Einstellungen konnten nicht gelesen werden: " + ex.Message, true);
                UiHelpers.ShowError(this, "Die Einstellungen konnten nicht gelesen werden:", ex);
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
            if (!UiHelpers.Confirm(this, "Gate '" + name + "' aus der Liste entfernen?" + Environment.NewLine + Environment.NewLine + "Die Änderung gilt erst nach 'Speichern'.")) return;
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
                        UiHelpers.ShowWarning(this, "Ungültige Ports im Gate '" + g.Name + "': " + g.Ports + Environment.NewLine + Environment.NewLine + "Erlaubt sind z. B. 3389 oder 80,443,8000-8100.");
                        return;
                    }
                    candidate.Gates.Add(g);
                }

                string err = candidate.Validate();
                if (err != "")
                {
                    UiHelpers.ShowWarning(this, "Die Einstellungen sind ungültig und wurden nicht gespeichert:" + Environment.NewLine + Environment.NewLine + err);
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
                SetStatus("Gespeichert um " + DateTime.Now.ToString("HH:mm:ss") + ". Der Dienst übernimmt die Änderungen automatisch (ca. 2 s).", false);
            }
            catch (InvalidOperationException ex)
            {
                UiHelpers.ShowWarning(this, "Die Einstellungen sind ungültig und wurden nicht gespeichert:" + Environment.NewLine + Environment.NewLine + ex.Message);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Die Einstellungen konnten nicht gespeichert werden:", ex);
            }
        }
    }
}
