using System;
using System.Threading;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.ServerTray
{
    internal static class Program
    {
        private const string InstanceMutexName = @"Local\Port2FA.ServerTray.Instance.v2";

        [STAThread]
        public static int Main()
        {
            try
            {
                return RunApp();
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show(
                        "Port2FA Server Tray startup error:\r\n\r\n" + ex.Message,
                        "Port2FA Server",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                catch
                {
                }
                return 1;
            }
        }

        private static int RunApp()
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
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, e) =>
                {
                    try
                    {
                        MessageBox.Show(
                            I18n.T("Unexpected error: ", "Unerwarteter Fehler: ") + e.Exception.Message,
                            "Port2FA Server",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                    catch
                    {
                    }
                };

                Application.Run(new TrayForm());
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show(
                        I18n.T("Unexpected error: ", "Unerwarteter Fehler: ") + ex.Message,
                        "Port2FA Server",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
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
