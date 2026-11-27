using System;
using System.Threading;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            I18n.LoadSaved();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) =>
            {
                UiHelpers.ShowError(null, I18n.T("Unexpected error:", "Unerwarteter Fehler:"), e.Exception);
            };

            try
            {
                using (var store = new ConfigStore())
                {
                    Application.Run(new MainForm(store));
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(null, I18n.T(
                    "The Manager could not be started (configuration under " + ConfigStore.DefaultDirectory() + "):",
                    "Der Manager konnte nicht gestartet werden (Konfiguration unter " + ConfigStore.DefaultDirectory() + "):"), ex);
            }
        }
    }
}
