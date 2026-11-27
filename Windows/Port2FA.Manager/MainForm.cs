using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Forms;
using Port2FA.Core;
using Port2FA.Ui;

namespace Port2FA.Manager
{
    public partial class MainForm : Form
    {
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
            ApplyLanguage();
        }

        public void ApplyLanguage()
        {
            tpLeases.Text = I18n.T("Accesses", "Zugänge");
            tpSettings.Text = I18n.T("Gates && Server", "Gates && Server");
            tpStatus.Text = I18n.T("Status && Check", "Status && Prüfung");
            LanguageMenu.ApplyButton(btnLanguage);
            btnDonate.Text = I18n.T("Donate", "Spenden");
            string dir = _store != null ? _store.Directory : "–";
            lblFooter.Text = string.Format(I18n.T(
                "Configuration: {0}  –  The service applies changes automatically (~2 s), a restart is never needed.",
                "Konfiguration: {0}  –  Der Dienst übernimmt Änderungen automatisch (ca. 2 s), ein Neustart ist nie nötig."), dir);
            ucLeasesTab.ApplyLanguage();
            ucSettingsTab.ApplyLanguage();
            ucStatusTab.ApplyLanguage();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            I18n.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();
            try
            {
                var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) Icon = appIcon;
            }
            catch { }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            I18n.LanguageChanged -= OnLanguageChanged;
            base.OnFormClosed(e);
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ApplyLanguage));
                return;
            }
            ApplyLanguage();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            if (_store == null) return;
            ucLeasesTab.Start();
            ucSettingsTab.Reload();
        }

        public void ShowMainWindow()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try
                {
                    if (IsHandleCreated) BeginInvoke(new Action(ShowMainWindow));
                }
                catch (InvalidOperationException)
                {
                }
                return;
            }
            try
            {
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Activate();
                BringToFront();
            }
            catch
            {
            }
        }

        private void btnLanguage_Click(object sender, EventArgs e)
        {
            LanguageMenu.ShowPopup(btnLanguage);
        }

        private void btnDonate_Click(object sender, EventArgs e)
        {
            using (var dlg = new DonateDialog())
            {
                dlg.ShowDialog(this);
            }
        }
    }
}
