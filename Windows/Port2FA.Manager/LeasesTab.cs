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
        private List<Lease> _lastLeases;
        private DateTime _lastRefreshTime;
        private string _lastErrorMessage;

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

        public void ApplyLanguage()
        {
            btnNew.Text = I18n.T("New Access", "Neuer Zugang");
            btnEdit.Text = I18n.T("Edit", "Bearbeiten");
            btnRevoke.Text = I18n.T("Revoke Access", "Freischaltung entziehen");
            btnRegen.Text = I18n.T("Re-provision", "Neu bereitstellen");
            btnDelete.Text = I18n.T("Delete", "Löschen");
            colId.HeaderText = "Id";
            colName.HeaderText = "Name";
            colAktiv.HeaderText = I18n.T("Active", "Aktiv");
            colGates.HeaderText = "Gates";
            colIp.HeaderText = I18n.T("Allowed IP", "Freigeschaltete IP");
            colLastSeen.HeaderText = I18n.T("Last Seen", "Zuletzt gesehen");
            colKnocks.HeaderText = I18n.T("Knocks", "Anzahl Klopfen");
            colIpChanges.HeaderText = I18n.T("IP Changes", "Anzahl IP-Wechsel");

            if (_lastErrorMessage != null)
            {
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = I18n.T("Could not read accesses: ", "Zugänge konnten nicht gelesen werden: ") + _lastErrorMessage;
            }
            else if (_lastLeases != null)
            {
                Populate(_lastLeases);
                lblStatus.ForeColor = SystemColors.GrayText;
                lblStatus.Text = FormatStatusText(_lastLeases.Count, _lastRefreshTime);
            }
        }

        private static string FormatStatusText(int count, DateTime time)
        {
            string ts = time.ToString("HH:mm:ss");
            return I18n.T(
                count + (count == 1 ? " access" : " accesses") + " – updated at " + ts,
                count + " Zugang/Zugänge – aktualisiert um " + ts);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            UiHelpers.EnableDoubleBuffering(dgvLeases);
            ApplyLanguage();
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
                _lastLeases = leases;
                _lastRefreshTime = DateTime.Now;
                _lastErrorMessage = null;
                Populate(leases);
                _lastStamp = stamp;
                lblStatus.ForeColor = SystemColors.GrayText;
                lblStatus.Text = FormatStatusText(leases.Count, _lastRefreshTime);
            }
            catch (Exception ex)
            {
                _lastErrorMessage = ex.Message;
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = I18n.T("Could not read accesses: ", "Zugänge konnten nicht gelesen werden: ") + ex.Message;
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
                        l.Enabled ? I18n.T("Yes", "Ja") : I18n.T("No", "Nein"),
                        string.IsNullOrWhiteSpace(l.Gates) || l.Gates.Trim() == "*" ? I18n.T("all", "alle") : l.Gates,
                        string.IsNullOrEmpty(l.Ip) ? "–" : l.Ip,
                        l.LastSeenUtc == DateTime.MinValue ? I18n.T("never", "nie") : l.LastSeenUtc.ToLocalTime().ToString(I18n.IsGerman ? "dd.MM.yyyy HH:mm:ss" : "yyyy-MM-dd HH:mm:ss"),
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
                    ShowLink(res.Lease, res.Secret, I18n.T("New Access", "Neuer Zugang"));
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("The access could not be created:", "Der Zugang konnte nicht angelegt werden:"), ex);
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
                UiHelpers.ShowError(this, I18n.T("The access could not be updated:", "Der Zugang konnte nicht geändert werden:"), ex);
            }
        }

        private void RevokeIp()
        {
            if (_store == null) return;
            Lease l = SelectedLease();
            if (l == null) return;
            if (!UiHelpers.Confirm(this, I18n.T(
                "Revoke access for " + Describe(l) + " (IP " + l.Ip + ")?" + Environment.NewLine + Environment.NewLine +
                "The IP will be blocked immediately. The client will regain access on the next knock.",
                "Freischaltung von " + Describe(l) + " (IP " + l.Ip + ") entziehen?" + Environment.NewLine + Environment.NewLine +
                "Die IP wird sofort gesperrt. Der Client bekommt beim nächsten Klopfen den Zugriff wieder."))) return;
            try
            {
                LeaseAdmin.RevokeIp(_store, l.Id);
                RefreshList(true);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("Could not revoke access:", "Die Freischaltung konnte nicht entzogen werden:"), ex);
            }
        }

        private void Regenerate()
        {
            if (_store == null) return;
            Lease l = SelectedLease();
            if (l == null) return;
            if (!UiHelpers.Confirm(this, I18n.T(
                "Re-provision access " + Describe(l) + "?" + Environment.NewLine + Environment.NewLine +
                "A new secret will be generated and the current IP access revoked. The client will have no access " +
                "until it imports the new link. The old secret becomes invalid immediately.",
                "Zugang " + Describe(l) + " neu bereitstellen?" + Environment.NewLine + Environment.NewLine +
                "Es wird ein neues Geheimnis erzeugt und die Freischaltung entzogen. Der Client hat keinen Zugriff, " +
                "bis er den neuen Link importiert hat. Das alte Geheimnis wird sofort ungültig."))) return;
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
                if (fresh == null) throw new InvalidOperationException(I18n.T("The access was deleted in the meantime.", "Der Zugang wurde zwischenzeitlich gelöscht."));
                ShowLink(fresh, secret, I18n.T("Access re-provisioned", "Zugang neu bereitgestellt"));
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("The access could not be re-provisioned:", "Der Zugang konnte nicht neu bereitgestellt werden:"), ex);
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
            if (!UiHelpers.Confirm(this, I18n.T(
                "Permanently delete access " + Describe(l) + "?" + Environment.NewLine + Environment.NewLine +
                "Its access will be revoked and the client will no longer be able to authenticate.",
                "Zugang " + Describe(l) + " endgültig löschen?" + Environment.NewLine + Environment.NewLine +
                "Die Freischaltung wird entzogen, der Client kann sich nicht mehr anmelden."))) return;
            try
            {
                LeaseAdmin.Delete(_store, l.Id);
                RefreshList(true);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("The access could not be deleted:", "Der Zugang konnte nicht gelöscht werden:"), ex);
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
