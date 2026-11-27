using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Manager
{
    internal static class UiHelpers
    {
        public const string AppTitle = "Port2FA Manager";

        /// <summary>Aktiviert Doppelpufferung (z. B. für DataGridView) ohne Custom-Control im Designer.</summary>
        public static void EnableDoubleBuffering(Control ctrl)
        {
            if (ctrl == null) return;
            PropertyInfo prop = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null) prop.SetValue(ctrl, true, null);
        }

        public static void ShowError(IWin32Window owner, string context, Exception ex)
        {
            MessageBox.Show(owner, context + Environment.NewLine + Environment.NewLine + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void ShowWarning(IWin32Window owner, string text)
        {
            MessageBox.Show(owner, text, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>Ja/Nein-Rueckfrage, Standard ist Nein.</summary>
        public static bool Confirm(IWin32Window owner, string text)
        {
            return MessageBox.Show(owner, text, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        /// <summary>
        /// Fuehrt work im Hintergrund aus und ruft done auf dem UI-Thread auf (Fehler als Exception, sonst null).
        /// Muss vom UI-Thread aus aufgerufen werden.
        /// </summary>
        public static void RunAsync<T>(Control owner, Func<T> work, Action<T, Exception> done)
        {
            TaskScheduler ui = TaskScheduler.FromCurrentSynchronizationContext();
            Task.Run(work).ContinueWith(tsk =>
            {
                if (owner.IsDisposed) return;
                try
                {
                    if (tsk.IsFaulted)
                    {
                        done(default(T), tsk.Exception.InnerException ?? (Exception)tsk.Exception);
                    }
                    else if (tsk.IsCanceled)
                    {
                        done(default(T), new OperationCanceledException());
                    }
                    else
                    {
                        done(tsk.Result, null);
                    }
                }
                catch (Exception ex)
                {
                    ShowError(owner, I18n.T("Unexpected error:", "Unerwarteter Fehler:"), ex);
                }
            }, ui);
        }
    }
}
