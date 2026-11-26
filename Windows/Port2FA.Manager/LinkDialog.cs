using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Port2FA.Manager
{
    /// <summary>Zeigt den Bereitstellungs-Link einmalig an (Kopieren / als Datei speichern).</summary>
    public partial class LinkDialog : Form
    {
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
            _link = link ?? "";
            _leaseName = leaseName ?? "";
            Text = title + " – Bereitstellungs-Link";
            ClientSize = new Size(640, hostMissing ? 430 : 360);
            lblHostWarning.Visible = hostMissing;
            txtLink.Text = _link;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(_link);
                _handled = true;
                MessageBox.Show(this, "Der Link liegt in der Zwischenablage. Löschen Sie ihn dort nach dem Einfügen (z. B. durch Kopieren eines anderen Texts).",
                    UiHelpers.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Der Link konnte nicht kopiert werden:", ex);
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
                if (fileName.Trim().Length == 0) fileName = "Zugang";
                using (var dlg = new SaveFileDialog())
                {
                    dlg.Title = "Bereitstellungs-Link speichern";
                    dlg.Filter = "Port2FA-Zugang (*.p2fa)|*.p2fa|Alle Dateien (*.*)|*.*";
                    dlg.DefaultExt = "p2fa";
                    dlg.FileName = fileName + ".p2fa";
                    dlg.OverwritePrompt = true;
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    File.WriteAllText(dlg.FileName, _link + "\r\n", new UTF8Encoding(false));
                    _handled = true;
                    MessageBox.Show(this, "Gespeichert: " + dlg.FileName + Environment.NewLine + Environment.NewLine + "Die Datei enthält das Geheimnis im Klartext. Löschen Sie sie nach der Übergabe.",
                        UiHelpers.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Die Datei konnte nicht gespeichert werden:", ex);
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
                if (!UiHelpers.Confirm(this, "Der Link wurde weder kopiert noch gespeichert und kann nicht erneut angezeigt werden " +
                                             "(nur über \"Neu bereitstellen\" mit neuem Geheimnis)." + Environment.NewLine + Environment.NewLine + "Trotzdem schließen?"))
                {
                    e.Cancel = true;
                }
            }
            base.OnFormClosing(e);
        }
    }
}
