using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.ServerTray
{
    /// <summary>Unsichtbares Host-Fenster für das Port2FA-Server-Systray-Symbol.</summary>
    public partial class TrayForm : Form
    {
        private const string AppTitle = "Port2FA Server";
        private const string ServiceName = "Port2FAService";
        private const int ErrorAccessDenied = 5;
        private const int ErrorServiceNotFound = 1060;
        private const int ErrorCancelled = 1223;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private sealed class ServiceState
        {
            public bool Installed;
            public ServiceControllerStatus Status;
        }

        private Icon _iconRunning;
        private Icon _iconStopped;
        private Icon _iconUnknown;
        private ServiceState _lastState;
        private bool _busy;
        private bool _started;

        public TrayForm()
        {
            InitializeComponent();
            if (!IsDesignTime)
            {
                WireEvents();
            }
        }

        private bool IsDesignTime => DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime;

        private void WireEvents()
        {
            trayMenu.Opening += (s, e) =>
            {
                ReloadLanguage();
                RefreshServiceStatus();
            };
            miService.DropDownOpening += (s, e) => RefreshServiceStatus();
            miStartService.Click += (s, e) => ControlService(true);
            miStopService.Click += (s, e) => ControlService(false);
            miSettings.Click += (s, e) => OpenManager();
            miExit.Click += (s, e) => ExitTray();
            trayIcon.DoubleClick += (s, e) => OpenManager();
            tmrStatus.Tick += (s, e) =>
            {
                ReloadLanguage();
                RefreshServiceStatus();
            };
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!IsDesignTime)
            {
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (IsDesignTime || _started) return;
            _started = true;
            BeginInvokeSafe(StartUp);
        }

        private void StartUp()
        {
            InitIcons();
            ReloadLanguage();
            trayIcon.Icon = _iconUnknown;
            trayIcon.Visible = true;
            RefreshServiceStatus();
            tmrStatus.Start();
        }

        private void InitIcons()
        {
            using (Icon baseIcon = LoadAppIcon())
            {
                _iconRunning = CreateBadgedIcon(baseIcon, Color.FromArgb(0, 160, 70));
                _iconStopped = CreateBadgedIcon(baseIcon, Color.FromArgb(205, 35, 35));
                _iconUnknown = CreateBadgedIcon(baseIcon, Color.FromArgb(130, 130, 130));
            }
            Icon = _iconUnknown;
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                return null;
            }
        }

        private static Icon CreateBadgedIcon(Icon baseIcon, Color dotColor)
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.Clear(Color.Transparent);
                    if (baseIcon != null)
                    {
                        g.DrawIcon(baseIcon, new Rectangle(0, 0, 32, 32));
                    }
                    else
                    {
                        using (var bg = new SolidBrush(Color.FromArgb(55, 75, 110)))
                        {
                            g.FillEllipse(bg, 2, 2, 28, 28);
                        }
                    }

                    // Kleiner Statuspunkt unten rechts (gruen = laeuft, rot = gestoppt, grau = unbekannt)
                    var dotRect = new Rectangle(18, 18, 13, 13);
                    using (var border = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(border, dotRect.X - 1, dotRect.Y - 1, dotRect.Width + 2, dotRect.Height + 2);
                    }
                    using (var dot = new SolidBrush(dotColor))
                    {
                        g.FillEllipse(dot, dotRect);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        private void ReloadLanguage()
        {
            try
            {
                I18n.LoadSaved();
            }
            catch
            {
            }
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            miService.Text = ServiceName;
            miStartService.Text = I18n.T("Start service", "Dienst starten");
            miStopService.Text = I18n.T("Stop service", "Dienst beenden");
            miSettings.Text = I18n.T("Settings", "Einstellungen");
            miExit.Text = I18n.T("Exit", "Beenden");

            if (_lastState != null)
            {
                ApplyServiceState(_lastState);
            }
            else
            {
                SetTrayTooltip(AppTitle);
            }
        }

        private static string StatusText(ServiceState state)
        {
            if (state == null) return I18n.T("checking …", "wird ermittelt …");
            if (!state.Installed) return I18n.T("not installed", "nicht installiert");
            switch (state.Status)
            {
                case ServiceControllerStatus.Running: return I18n.T("running", "läuft");
                case ServiceControllerStatus.Stopped: return I18n.T("stopped", "beendet");
                case ServiceControllerStatus.StartPending: return I18n.T("starting …", "wird gestartet …");
                case ServiceControllerStatus.StopPending: return I18n.T("stopping …", "wird beendet …");
                case ServiceControllerStatus.Paused: return I18n.T("paused", "angehalten");
                case ServiceControllerStatus.PausePending: return I18n.T("pausing …", "wird angehalten …");
                case ServiceControllerStatus.ContinuePending: return I18n.T("resuming …", "wird fortgesetzt …");
                default: return state.Status.ToString();
            }
        }

        private void SetTrayTooltip(string text)
        {
            try
            {
                if (text.Length > 63) text = text.Substring(0, 63);
                trayIcon.Text = text;
            }
            catch
            {
            }
        }

        private void ApplyServiceState(ServiceState state)
        {
            _lastState = state;
            Icon targetIcon = _iconUnknown;
            if (state != null && state.Installed)
            {
                if (state.Status == ServiceControllerStatus.Running)
                {
                    targetIcon = _iconRunning;
                }
                else if (state.Status == ServiceControllerStatus.Stopped)
                {
                    targetIcon = _iconStopped;
                }
            }

            if (targetIcon != null && !ReferenceEquals(trayIcon.Icon, targetIcon))
            {
                trayIcon.Icon = targetIcon;
            }

            string tip = string.Format(I18n.T("Port2FA Server – {0}", "Port2FA Server – {0}"), StatusText(state));
            SetTrayTooltip(tip);

            if (_busy)
            {
                miStartService.Enabled = false;
                miStopService.Enabled = false;
            }
            else if (state != null && state.Installed)
            {
                miStartService.Enabled = state.Status == ServiceControllerStatus.Stopped;
                miStopService.Enabled = state.Status == ServiceControllerStatus.Running;
            }
            else
            {
                miStartService.Enabled = false;
                miStopService.Enabled = false;
            }
        }

        private static ServiceState QueryService()
        {
            try
            {
                using (var sc = new ServiceController(ServiceName))
                {
                    return new ServiceState { Installed = true, Status = sc.Status };
                }
            }
            catch (InvalidOperationException ex)
            {
                var w32 = ex.InnerException as Win32Exception;
                if (w32 != null && w32.NativeErrorCode == ErrorServiceNotFound)
                {
                    return new ServiceState { Installed = false };
                }
                throw;
            }
        }

        private void RefreshServiceStatus()
        {
            if (_busy || IsDisposed) return;
            Task.Run(() =>
            {
                try
                {
                    return QueryService();
                }
                catch
                {
                    return null;
                }
            }).ContinueWith(t =>
            {
                BeginInvokeSafe(() =>
                {
                    if (t.Result != null)
                    {
                        ApplyServiceState(t.Result);
                    }
                });
            });
        }

        private static bool IsAccessDenied(Exception ex)
        {
            for (Exception cur = ex; cur != null; cur = cur.InnerException)
            {
                if (cur is UnauthorizedAccessException) return true;
                if (cur is Win32Exception w32 && w32.NativeErrorCode == ErrorAccessDenied) return true;
            }
            return false;
        }

        private void ControlService(bool start)
        {
            if (_busy) return;
            _busy = true;
            miStartService.Enabled = false;
            miStopService.Enabled = false;
            SetTrayTooltip(string.Format(
                I18n.T("Port2FA Server – {0}", "Port2FA Server – {0}"),
                start ? I18n.T("starting …", "wird gestartet …") : I18n.T("stopping …", "wird beendet …")));

            Task.Run(() =>
            {
                Exception error = null;
                bool cancelled = false;
                try
                {
                    using (var sc = new ServiceController(ServiceName))
                    {
                        if (start)
                        {
                            if (sc.Status == ServiceControllerStatus.Stopped)
                            {
                                sc.Start();
                                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
                            }
                        }
                        else
                        {
                            if (sc.Status == ServiceControllerStatus.Running)
                            {
                                sc.Stop();
                                sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                            }
                        }
                    }
                }
                catch (Exception ex) when (IsAccessDenied(ex))
                {
                    // Ohne Adminrechte: einmalige UAC-Erhöhung über net.exe start/stop
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "net.exe",
                            Arguments = (start ? "start " : "stop ") + ServiceName,
                            Verb = "runas",
                            UseShellExecute = true,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };
                        using (var p = Process.Start(psi))
                        {
                            if (p != null)
                            {
                                p.WaitForExit(30000);
                                if (p.ExitCode != 0)
                                {
                                    error = new InvalidOperationException("ExitCode " + p.ExitCode);
                                }
                            }
                        }
                    }
                    catch (Win32Exception w32) when (w32.NativeErrorCode == ErrorCancelled)
                    {
                        cancelled = true;
                    }
                    catch (Exception uacEx)
                    {
                        error = uacEx;
                    }
                }
                catch (Exception ex)
                {
                    error = ex;
                }

                ServiceState nextState = null;
                try { nextState = QueryService(); } catch { }

                BeginInvokeSafe(() =>
                {
                    _busy = false;
                    if (nextState != null) ApplyServiceState(nextState);
                    if (!cancelled && error != null)
                    {
                        string title = start
                            ? I18n.T("Could not start the service:", "Der Dienst konnte nicht gestartet werden:")
                            : I18n.T("Could not stop the service:", "Der Dienst konnte nicht beendet werden:");
                        MessageBox.Show(title + Environment.NewLine + Environment.NewLine + error.Message,
                            AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                });
            });
        }

        private void OpenManager()
        {
            ReloadLanguage();
            string managerExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Port2FAManager.exe");
            if (!File.Exists(managerExe))
            {
                MessageBox.Show(
                    I18n.T("Port2FA Manager was not found:", "Port2FA Manager wurde nicht gefunden:") +
                    Environment.NewLine + Environment.NewLine + managerExe,
                    AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = managerExe,
                    WorkingDirectory = Path.GetDirectoryName(managerExe) ?? AppDomain.CurrentDomain.BaseDirectory,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (Win32Exception w32) when (w32.NativeErrorCode == ErrorCancelled)
            {
                // Benutzer hat UAC-Abfrage abgebrochen.
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    I18n.T("Could not open Port2FA Manager:", "Port2FA Manager konnte nicht geöffnet werden:") +
                    Environment.NewLine + Environment.NewLine + ex.Message,
                    AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ExitTray()
        {
            try
            {
                tmrStatus.Stop();
                trayIcon.Visible = false;
            }
            catch
            {
            }
            Close();
            Application.Exit();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (!IsDesignTime)
            {
                try
                {
                    tmrStatus.Stop();
                    trayIcon.Visible = false;
                    trayIcon.Icon = null;
                    if (_iconRunning != null) { _iconRunning.Dispose(); _iconRunning = null; }
                    if (_iconStopped != null) { _iconStopped.Dispose(); _iconStopped = null; }
                    if (_iconUnknown != null) { _iconUnknown.Dispose(); _iconUnknown = null; }
                }
                catch
                {
                }
            }
            base.OnFormClosed(e);
        }

        private void BeginInvokeSafe(Action action)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}
