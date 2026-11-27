using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    /// <summary>Zeigt den Bereitstellungs-Link einmalig an (Kopieren / als Datei speichern).</summary>
    public partial class LinkDialog : Form
    {
        private string _title = "";
        private string _link = "";
        private string _leaseName = "";
        private bool _handled;

        public LinkDialog()
        {
            InitializeComponent();
        }

        public LinkDialog(string title, string leaseName, string link, bool hostMissing) : this()
        {
            Init(title, leaseName, link, hostMissing);
        }

        public void Init(string title, string leaseName, string link, bool hostMissing)
        {
            _title = title ?? "";
            _link = link ?? "";
            _leaseName = leaseName ?? "";
            ClientSize = new Size(640, hostMissing ? 430 : 360);
            lblHostWarning.Visible = hostMissing;
            txtLink.Text = _link;
            ApplyLanguage();
        }

        public void ApplyLanguage()
        {
            string suffix = I18n.T("Provisioning Link", "Bereitstellungs-Link");
            Text = string.IsNullOrEmpty(_title) ? suffix : _title + " – " + suffix;
            lblWarning.Text = I18n.T(
                "ATTENTION: This link contains the access secret in plain text. It is shown ONLY ONCE and not stored anywhere. Share it exclusively via a secure channel (in person or encrypted).",
                "ACHTUNG: Dieser Link enthält das Geheimnis des Zugangs im Klartext. Er wird nur EINMAL angezeigt und nirgends gespeichert. Geben Sie ihn ausschließlich über einen sicheren Kanal weiter (persönlich oder verschlüsselt).");
            lblHostWarning.Text = I18n.T(
                "WARNING: \"PublicHost\" is empty. The link contains the placeholder \"SERVER\" instead of a server name. Enter the server name in the \"Gates & Server\" tab and re-provision the access (or replace SERVER in the link manually).",
                "WARNUNG: \"PublicHost\" ist leer. Der Link enthält den Platzhalter \"SERVER\" statt eines Servernamens. Tragen Sie den Servernamen im Tab \"Gates & Server\" ein und stellen Sie den Zugang neu bereit (oder ersetzen Sie SERVER im Link von Hand).");
            btnCopy.Text = I18n.T("Copy", "Kopieren");
            btnSave.Text = I18n.T("Save as File (.p2fa)…", "Als Datei speichern (.p2fa)…");
            btnClose.Text = I18n.T("Close", "Schließen");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            ApplyLanguage();
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(_link);
                _handled = true;
                MessageBox.Show(this, I18n.T(
                    "The link has been copied to the clipboard. Clear it after pasting (e.g. by copying another text).",
                    "Der Link liegt in der Zwischenablage. Löschen Sie ihn dort nach dem Einfügen (z. B. durch Kopieren eines anderen Texts)."),
                    UiHelpers.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("Could not copy the link:", "Der Link konnte nicht kopiert werden:"), ex);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                string fileName = _leaseName;
                foreach (char c in Path.GetInvalidFileNameChars())
                {
                    fileName = fileName.Replace(c, '_');
                }
                if (fileName.Trim().Length == 0) fileName = I18n.T("Access", "Zugang");
                using (var dlg = new SaveFileDialog())
                {
                    dlg.Title = I18n.T("Save Provisioning Link", "Bereitstellungs-Link speichern");
                    dlg.Filter = I18n.T("Port2FA Access (*.p2fa)|*.p2fa|All Files (*.*)|*.*", "Port2FA-Zugang (*.p2fa)|*.p2fa|Alle Dateien (*.*)|*.*");
                    dlg.DefaultExt = "p2fa";
                    dlg.FileName = fileName + ".p2fa";
                    dlg.OverwritePrompt = true;
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    File.WriteAllText(dlg.FileName, _link + "\r\n", new UTF8Encoding(false));
                    _handled = true;
                    MessageBox.Show(this, I18n.T(
                        "Saved: " + dlg.FileName + Environment.NewLine + Environment.NewLine + "The file contains the secret in plain text. Delete it after handover.",
                        "Gespeichert: " + dlg.FileName + Environment.NewLine + Environment.NewLine + "Die Datei enthält das Geheimnis im Klartext. Löschen Sie sie nach der Übergabe."),
                        UiHelpers.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("Could not save the file:", "Die Datei konnte nicht gespeichert werden:"), ex);
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                base.OnFormClosing(e);
                return;
            }
            if (!_handled && e.CloseReason == CloseReason.UserClosing)
            {
                if (!UiHelpers.Confirm(this, I18n.T(
                    "The link has neither been copied nor saved and cannot be displayed again (only via \"Re-provision\" with a new secret)." + Environment.NewLine + Environment.NewLine + "Close anyway?",
                    "Der Link wurde weder kopiert noch gespeichert und kann nicht erneut angezeigt werden (nur über \"Neu bereitstellen\" mit neuem Geheimnis)." + Environment.NewLine + Environment.NewLine + "Trotzdem schließen?")))
                {
                    e.Cancel = true;
                }
            }
            base.OnFormClosing(e);
        }
    }
}
