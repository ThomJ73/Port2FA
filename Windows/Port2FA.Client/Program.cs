using System;
using System.Threading;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Client
{
    internal static class Program
    {
        private const string InstanceMutexName = @"Local\Port2FA.Client.Instance.v2";

        [STAThread]
        public static int Main(string[] args)
        {
            I18n.LoadSaved();
            bool startHidden = false;
            string importArg = "";
            try
            {
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.IsNullOrWhiteSpace(a)) continue;
                        if (CliMode.IsCliCommand(a)) return CliMode.Run(a);
                        string trimmed = a.Trim();
                        if (string.Equals(trimmed, "/tray", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(trimmed, "-tray", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(trimmed, "--tray", StringComparison.OrdinalIgnoreCase))
                        {
                            startHidden = true;
                        }
                        else if (importArg.Length == 0)
                        {
                            importArg = trimmed;
                        }
                    }
                }
            }
            catch
            {
            }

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
                    // Zweite Instanz: erste nach vorn holen bzw. Import uebergeben.
                    string msg = importArg.Length > 0 ? "IMPORT\t" + importArg : "SHOW";
                    if (!InstanceChannel.Send(msg))
                    {
                        MessageBox.Show(I18n.T("Port2FA Client is already running (system tray).",
                                               "Port2FA Client läuft bereits (Infobereich der Taskleiste)."),
                                        "Port2FA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (sender, e) =>
                {
                    // Nie abstuerzen: Fehler anzeigen, weiterlaufen. Keine Geheimnisse in der Meldung.
                    try
                    {
                        MessageBox.Show(I18n.T("Unexpected error: ", "Unerwarteter Fehler: ") + e.Exception.GetType().Name + " – " + e.Exception.Message,
                                        "Port2FA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    catch
                    {
                    }
                };
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

                var form = new MainForm(startHidden, importArg);
                var channel = new InstanceChannel(form.HandleExternalMessage);
                channel.StartListening();
                try
                {
                    Application.Run(form);
                }
                finally
                {
                    channel.StopListening();
                }
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show(I18n.T("Port2FA Client could not be started: ", "Port2FA Client konnte nicht gestartet werden: ") + ex.Message,
                                    "Port2FA", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch
                {
                }
                return 1;
            }
            finally
            {
                if (createdNew && mtx != null)
                {
                    try
                    {
                        mtx.ReleaseMutex();
                    }
                    catch
                    {
                    }
                }
                if (mtx != null)
                {
                    try
                    {
                        mtx.Dispose();
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}
