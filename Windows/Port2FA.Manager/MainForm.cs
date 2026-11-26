using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    public partial class MainForm : Form
    {
        private const string DonatePayPalAccount = "thomj@hotmail.ch";
        private const string DonatePayPalUrl = "https://www.paypal.com/donate/?business=thomj%40hotmail.ch&currency_code=USD&amount=100&item_name=Port2FA+Server";

        private ConfigStore _store;

        public MainForm()
        {
            InitializeComponent();
        }

        public MainForm(ConfigStore store) : this()
        {
            Init(store);
        }

        public void Init(ConfigStore store)
        {
            _store = store;
            ucLeasesTab.Init(store);
            ucSettingsTab.Init(store);
            ucStatusTab.Init(store);
            lblFooter.Text = "Konfiguration: " + store.Directory + "  –  Der Dienst übernimmt Änderungen automatisch (ca. 2 s), ein Neustart ist nie nötig.";
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            if (_store == null) return;
            ucLeasesTab.Start();
            ucSettingsTab.Reload();
        }

        private void btnDonate_Click(object sender, EventArgs e)
        {
            string text =
                "Port2FA ist ein Pay-what-you-want-Projekt." + Environment.NewLine + Environment.NewLine +
                "Wenn Sie Port2FA im Business-Umfeld einsetzen, bitten wir Sie, pro gesichertem Server 100 $ an das folgende PayPal-Konto zu spenden:" + Environment.NewLine + Environment.NewLine +
                "PayPal: " + DonatePayPalAccount + Environment.NewLine + Environment.NewLine +
                "• Ja: PayPal-Spendenseite im Browser öffnen" + Environment.NewLine +
                "• Nein: PayPal-Adresse in die Zwischenablage kopieren";

            DialogResult res = MessageBox.Show(this, text, "Port2FA unterstützen (Donate)", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);
            if (res == DialogResult.Yes)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(DonatePayPalUrl) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Browser konnte nicht geöffnet werden. PayPal-Konto: " + DonatePayPalAccount, ex);
                }
            }
            else if (res == DialogResult.No)
            {
                try
                {
                    Clipboard.SetText(DonatePayPalAccount);
                    MessageBox.Show(this, "Die PayPal-Adresse (" + DonatePayPalAccount + ") wurde in die Zwischenablage kopiert.", "Kopiert", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Zwischenablage nicht erreichbar.", ex);
                }
            }
        }
    }
}
