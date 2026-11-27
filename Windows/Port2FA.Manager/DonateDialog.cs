using System;
using System.Diagnostics;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    public partial class DonateDialog : Form
    {
        private const string PayPalUrl = "https://paypal.me/thomj73";
        private const string GitHubUrl = "https://github.com/sponsors/ThomJ73";

        public DonateDialog()
        {
            InitializeComponent();
        }

        public void ApplyLanguage()
        {
            // Keep the English donation message unchanged by design.
        }

        private void lnkPayPal_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenUrl(PayPalUrl);
            lnkPayPal.LinkVisited = true;
        }

        private void lnkGitHub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenUrl(GitHubUrl);
            lnkGitHub.LinkVisited = true;
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, I18n.T("Could not open browser. Link: ", "Browser konnte nicht geöffnet werden. Link: ") + url, ex);
            }
        }
    }
}
