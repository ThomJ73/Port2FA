using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    /// <summary>Dialog zum Anlegen (lease = null) oder Bearbeiten eines Zugangs.</summary>
    public partial class LeaseEditDialog : Form
    {
        private bool _isNew;
        private bool _hasGates = true;

        public string LeaseName
        {
            get { return txtName.Text.Trim(); }
        }

        public bool LeaseEnabled
        {
            get { return chkEnabled.Checked; }
        }

        /// <summary>"*" für alle Gates, sonst Komma-Liste der gewählten Gate-Namen.</summary>
        public string GatesText
        {
            get
            {
                if (chkAllGates.Checked) return "*";
                var names = new List<string>();
                foreach (object item in clbGates.CheckedItems)
                {
                    names.Add((string)item);
                }
                return string.Join(",", names);
            }
        }

        public LeaseEditDialog()
        {
            InitializeComponent();
        }

        public LeaseEditDialog(Lease lease, Port2FASettings settings) : this()
        {
            Init(lease, settings);
        }

        public void Init(Lease lease, Port2FASettings settings)
        {
            _isNew = lease == null;
            _hasGates = settings != null && settings.Gates.Count > 0;
            chkEnabled.Visible = !_isNew;
            chkAllGates.Checked = _isNew || lease.Gates == null || lease.Gates.Trim() == "*" || lease.Gates.Trim() == "";

            var known = new List<string>();
            if (settings != null)
            {
                foreach (Gate g in settings.Gates)
                {
                    known.Add(g.Name);
                }
            }
            if (!_isNew)
            {
                txtName.Text = lease.Name;
                chkEnabled.Checked = lease.Enabled;
                // Gates, die der Zugang nennt, aber nicht mehr konfiguriert sind, bleiben sichtbar (sonst gingen sie unbemerkt verloren).
                if (!chkAllGates.Checked)
                {
                    foreach (string n in lease.Gates.Split(','))
                    {
                        string t = n.Trim();
                        if (t.Length > 0 && !known.Exists(k => string.Equals(k, t, StringComparison.OrdinalIgnoreCase)))
                        {
                            known.Add(t);
                        }
                    }
                }
            }

            clbGates.Items.Clear();
            foreach (string n in known)
            {
                bool isChecked = false;
                if (!_isNew && !chkAllGates.Checked) isChecked = lease.AllowsGate(n);
                clbGates.Items.Add(n, isChecked);
            }
            clbGates.Enabled = !chkAllGates.Checked;

            ApplyLanguage();
        }

        public void ApplyLanguage()
        {
            Text = _isNew ? I18n.T("New Access", "Neuer Zugang") : I18n.T("Edit Access", "Zugang bearbeiten");
            lblName.Text = "Name:";
            chkEnabled.Text = I18n.T("Active", "Aktiv");
            chkAllGates.Text = I18n.T("All Gates (including future ones)", "Alle Gates (auch später angelegte)");
            lblHint.Text = !_hasGates
                ? I18n.T("No gates configured yet (tab \"Gates & Server\").", "Es sind noch keine Gates konfiguriert (Tab \"Gates & Server\").")
                : I18n.T("Gates this access may open:", "Gates, die der Zugang öffnen darf:");
            btnOk.Text = "OK";
            btnCancel.Text = I18n.T("Cancel", "Abbrechen");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            ApplyLanguage();
        }

        private void chkAllGates_CheckedChanged(object sender, EventArgs e)
        {
            clbGates.Enabled = !chkAllGates.Checked;
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (LeaseName.Length == 0)
            {
                UiHelpers.ShowWarning(this, I18n.T("Please enter a name (e.g. device or partner).", "Bitte einen Namen eingeben (z. B. Gerät oder Partner)."));
                txtName.Focus();
                return;
            }
            if (!chkAllGates.Checked && clbGates.CheckedItems.Count == 0)
            {
                UiHelpers.ShowWarning(this, I18n.T("Please select at least one gate or check \"All Gates\".", "Bitte mindestens ein Gate wählen oder \"Alle Gates\" ankreuzen."));
                return;
            }
            DialogResult = DialogResult.OK;
        }
    }
}
