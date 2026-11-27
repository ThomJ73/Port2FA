using System;
using System.Threading;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    internal static class Program
    {
        private const string InstanceMutexName = @"Local\Port2FA.Manager.Instance.v2";

        [STAThread]
        public static void Main()
        {
            I18n.LoadSaved();

            bool createdNew = false;
            Mutex mtx = null;
            try
            {
                mtx = new Mutex(true, InstanceMutexName, out createdNew);
            }
            catch
            {
                createdNew = true;
            }

            try
            {
                if (!createdNew)
                {
                    if (!InstanceChannel.Send("SHOW"))
                    {
                        MessageBox.Show(
                            I18n.T("Port2FA Manager is already running.", "Port2FA Manager läuft bereits."),
                            UiHelpers.AppTitle,
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, e) =>
                {
                    UiHelpers.ShowError(null, I18n.T("Unexpected error:", "Unerwarteter Fehler:"), e.Exception);
                };

                using (var store = new ConfigStore())
                {
                    var form = new MainForm(store);
                    var channel = new InstanceChannel(_ => form.ShowMainWindow());
                    channel.StartListening();
                    try
                    {
                        Application.Run(form);
                    }
                    finally
                    {
                        channel.StopListening();
                    }
                }
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(null, I18n.T(
                    "The Manager could not be started (configuration under " + ConfigStore.DefaultDirectory() + "):",
                    "Der Manager konnte nicht gestartet werden (Konfiguration unter " + ConfigStore.DefaultDirectory() + "):"), ex);
            }
            finally
            {
                if (createdNew && mtx != null)
                {
                    try { mtx.ReleaseMutex(); } catch { }
                }
                if (mtx != null)
                {
                    try { mtx.Dispose(); } catch { }
                }
            }
        }
    }
}
