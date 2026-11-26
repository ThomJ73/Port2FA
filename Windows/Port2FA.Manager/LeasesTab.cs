using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    /// <summary>Tab "Zugänge": Liste der Leases und Verwaltungsaktionen.</summary>
    public partial class LeasesTab : UserControl
    {
        private ConfigStore _store;
        private string _lastStamp = null;
        private bool _refreshing;

        public LeasesTab()
        {
            InitializeComponent();
        }

        public LeasesTab(ConfigStore store) : this()
        {
            Init(store);
        }

        public void Init(ConfigStore store)
        {
            _store = store;
            UpdateButtons();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            UiHelpers.EnableDoubleBuffering(dgvLeases);
            UpdateButtons();
        }

        public void Start()
        {
            if (_store == null) return;
            RefreshList(true);
            tmrRefresh.Start();
        }

        // ---------- Ereignisse ----------

        private void btnNew_Click(object sender, EventArgs e)
        {
            NewLease();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            EditLease();
        }

        private void btnRevoke_Click(object sender, EventArgs e)
        {
            RevokeIp();
        }

        private void btnRegen_Click(object sender, EventArgs e)
        {
            Regenerate();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            DeleteLease();
        }

        private void dgvLeases_SelectionChanged(object sender, EventArgs e)
        {
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            UpdateButtons();
        }

        private void dgvLeases_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) EditLease();
        }

        private void tmrRefresh_Tick(object sender, EventArgs e)
        {
            RefreshList(false);
        }

        // ---------- Anzeige ----------

        private void RefreshList(bool force)
        {
            if (_store == null || _refreshing) return;
            _refreshing = true;
            try
            {
                string stamp = _store.GetStamp();
                if (!force && stamp == _lastStamp) return;
                List<Lease> leases = _store.LoadLeases();
                Populate(leases);
                _lastStamp = stamp;
                lblStatus.ForeColor = SystemColors.GrayText;
                lblStatus.Text = leases.Count + " Zugang/Zugänge – aktualisiert um " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = "Zugänge konnten nicht gelesen werden: " + ex.Message;
            }
            finally
            {
                _refreshing = false;
            }
        }

        private void Populate(List<Lease> leases)
        {
            Lease selected = SelectedLease();
            uint selectedId = selected == null ? 0U : selected.Id;
            int firstRow = dgvLeases.RowCount > 0 ? dgvLeases.FirstDisplayedScrollingRowIndex : -1;

            dgvLeases.SuspendLayout();
            try
            {
                dgvLeases.Rows.Clear();
                foreach (Lease l in leases)
                {
                    int idx = dgvLeases.Rows.Add(
                        l.Id.ToString(),
                        l.Name,
                        l.Enabled ? "Ja" : "Nein",
                        string.IsNullOrWhiteSpace(l.Gates) || l.Gates.Trim() == "*" ? "alle" : l.Gates,
                        string.IsNullOrEmpty(l.Ip) ? "–" : l.Ip,
                        l.LastSeenUtc == DateTime.MinValue ? "nie" : l.LastSeenUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"),
                        l.KnockCount.ToString(),
                        l.IpChangeCount.ToString());
                    dgvLeases.Rows[idx].Tag = l;
                }

                dgvLeases.ClearSelection();
                if (selected != null)
                {
                    foreach (DataGridViewRow row in dgvLeases.Rows)
                    {
                        var l = row.Tag as Lease;
                        if (l != null && l.Id == selectedId)
                        {
                            dgvLeases.CurrentCell = row.Cells[0];
                            row.Selected = true;
                            break;
                        }
                    }
                }
                if (firstRow >= 0 && firstRow < dgvLeases.RowCount)
                {
                    try
                    {
                        dgvLeases.FirstDisplayedScrollingRowIndex = firstRow;
                    }
                    catch (InvalidOperationException)
                    {
                        // Tabelle (noch) nicht sichtbar: Scrollposition egal.
                    }
                }
            }
            finally
            {
                dgvLeases.ResumeLayout();
            }
            UpdateButtons();
        }

        private Lease SelectedLease()
        {
            if (dgvLeases.SelectedRows.Count == 0) return null;
            return dgvLeases.SelectedRows[0].Tag as Lease;
        }

        private void UpdateButtons()
        {
            Lease l = SelectedLease();
            btnEdit.Enabled = l != null;
            btnRegen.Enabled = l != null;
            btnDelete.Enabled = l != null;
            btnRevoke.Enabled = l != null && !string.IsNullOrEmpty(l.Ip);
        }

        private static string Describe(Lease l)
        {
            return "'" + l.Name + "' (Id " + l.Id + ")";
        }

        // ---------- Aktionen ----------

        private void NewLease()
        {
            if (_store == null) return;
            try
            {
                Port2FASettings settings = _store.LoadSettings();
                using (var dlg = new LeaseEditDialog(null, settings))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    NewLeaseResult res = LeaseAdmin.CreateLease(_store, dlg.LeaseName, dlg.GatesText);
                    RefreshList(true);
                    ShowLink(res.Lease, res.Secret, "Neuer Zugang");
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Der Zugang konnte nicht angelegt werden:", ex);
            }
        }

        private void EditLease()
        {
            if (_store == null) return;
            Lease l = SelectedLease();
            if (l == null) return;
            try
            {
                Port2FASettings settings = _store.LoadSettings();
                using (var dlg = new LeaseEditDialog(l, settings))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    LeaseAdmin.Update(_store, l.Id, dlg.LeaseName, dlg.LeaseEnabled, dlg.GatesText);
                    RefreshList(true);
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Der Zugang konnte nicht geändert werden:", ex);
            }
        }

        private void RevokeIp()
        {
            if (_store == null) return;
            Lease l = SelectedLease();
            if (l == null) return;
            if (!UiHelpers.Confirm(this, "Freischaltung von " + Describe(l) + " (IP " + l.Ip + ") entziehen?" + Environment.NewLine + Environment.NewLine +
                                         "Die IP wird sofort gesperrt. Der Client bekommt beim nächsten Klopfen den Zugriff wieder.")) return;
            try
            {
                LeaseAdmin.RevokeIp(_store, l.Id);
                RefreshList(true);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Die Freischaltung konnte nicht entzogen werden:", ex);
            }
        }

        private void Regenerate()
        {
            if (_store == null) return;
            Lease l = SelectedLease();
            if (l == null) return;
            if (!UiHelpers.Confirm(this, "Zugang " + Describe(l) + " neu bereitstellen?" + Environment.NewLine + Environment.NewLine +
                                         "Es wird ein neues Geheimnis erzeugt und die Freischaltung entzogen. Der Client hat keinen Zugriff, " +
                                         "bis er den neuen Link importiert hat. Das alte Geheimnis wird sofort ungültig.")) return;
            byte[] secret = null;
            try
            {
                secret = LeaseAdmin.RegenerateSecret(_store, l.Id);
                RefreshList(true);
                Lease fresh = null;
                foreach (Lease x in _store.LoadLeases())
                {
                    if (x.Id == l.Id) fresh = x;
                }
                if (fresh == null) throw new InvalidOperationException("Der Zugang wurde zwischenzeitlich gelöscht.");
                ShowLink(fresh, secret, "Zugang neu bereitgestellt");
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Der Zugang konnte nicht neu bereitgestellt werden:", ex);
            }
            finally
            {
                if (secret != null) Array.Clear(secret, 0, secret.Length);
            }
        }

        private void DeleteLease()
        {
            if (_store == null) return;
            Lease l = SelectedLease();
            if (l == null) return;
            if (!UiHelpers.Confirm(this, "Zugang " + Describe(l) + " endgültig löschen?" + Environment.NewLine + Environment.NewLine +
                                         "Die Freischaltung wird entzogen, der Client kann sich nicht mehr anmelden.")) return;
            try
            {
                LeaseAdmin.Delete(_store, l.Id);
                RefreshList(true);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Der Zugang konnte nicht gelöscht werden:", ex);
            }
        }

        /// <summary>Zeigt den Bereitstellungs-Link (einmalig) und löscht das Geheimnis danach aus dem Speicher.</summary>
        private void ShowLink(Lease lease, byte[] secret, string title)
        {
            try
            {
                Port2FASettings settings = _store.LoadSettings();
                string link = LeaseAdmin.BuildLink(settings, lease, secret);
                using (var dlg = new LinkDialog(title, lease.Name, link, string.IsNullOrWhiteSpace(settings.PublicHost)))
                {
                    dlg.ShowDialog(this);
                }
            }
            finally
            {
                Array.Clear(secret, 0, secret.Length);
            }
        }
    }
}
