using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Port2FA.Core;

namespace Port2FA.Client
{
    /// <summary>Hauptfenster mit Zugangsliste, Auto-Modus und Infobereich-Symbol.</summary>
    public partial class MainForm : Form
    {
        private const string AppTitle = "Port2FA Client";
        private const int MaxRetries = 3;

        // --- Zustand ---
        private Icon _iconGray;
        private Icon _iconGreen;
        private Icon _iconRed;
        private readonly HashSet<string> _busy = new HashSet<string>();
        private readonly Dictionary<string, KnockReport> _overlay = new Dictionary<string, KnockReport>();
        private int _running;
        private bool _rerun;
        private bool _runHadFailure;
        private int _retryCount;
        private bool _exiting;
        private bool _startHidden;
        private bool _started;
        private bool _loading;
        private bool _hintShown;
        private bool _importOpen;
        private bool _alertOpen;
        private int _okCount;
        private int _totalCount;
        private readonly string _initialImport = "";

        public MainForm()
        {
            InitializeComponent();
        }

        public MainForm(bool startHidden, string importArg) : this()
        {
            _startHidden = startHidden;
            _initialImport = importArg ?? "";

            _iconGray = AppIcons.Create(Color.FromArgb(120, 120, 120));
            _iconGreen = AppIcons.Create(Color.FromArgb(0, 140, 60));
            _iconRed = AppIcons.Create(Color.FromArgb(200, 30, 30));
            Icon = _iconGray;

            trayIcon.Icon = _iconGray;
            trayIcon.Text = AppTitle;
            trayIcon.Visible = true;

            WireEvents();
        }

        private bool IsDesignTime => DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime;

        private void WireEvents()
        {
            miListKnock.Click += OnKnockClick;
            miListRemove.Click += OnRemoveClick;
            lstAccess.KeyDown += OnListKeyDown;

            btnKnock.Click += OnKnockClick;
            btnImport.Click += OnImportClick;
            btnRemove.Click += OnRemoveClick;
            chkAuto.CheckedChanged += OnSettingsChanged;
            numInterval.ValueChanged += OnSettingsChanged;
            chkStart.CheckedChanged += OnStartWithWindowsChanged;

            miTrayOpen.Click += (s, e) => ShowMainWindow();
            miTrayKnock.Click += (s, e) => StartKnock(null, false);
            miTrayExit.Click += (s, e) => ExitApplication();
            trayIcon.DoubleClick += (s, e) => ShowMainWindow();
            trayIcon.BalloonTipClicked += (s, e) => ShowMainWindow();

            timerAuto.Tick += OnAutoTick;
            timerDebounce.Tick += OnDebounceTick;
            timerRetry.Tick += OnRetryTick;
            DragEnter += OnFormDragEnter;
            DragDrop += OnFormDragDrop;
        }

        #region Fenster, Start und Ende

        protected override void SetVisibleCore(bool value)
        {
            if (!IsDesignTime && _startHidden)
            {
                _startHidden = false;
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (IsDesignTime) return;
            if (!_started)
            {
                _started = true;
                BeginInvokeSafe(StartUp);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            if (IsDesignTime) return;
            base.OnLoad(e);
        }

        protected override void OnShown(EventArgs e)
        {
            if (IsDesignTime) return;
            base.OnShown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsDesignTime)
            {
                base.OnFormClosing(e);
                return;
            }
            if (!_exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (!_hintShown)
                {
                    _hintShown = true;
                    try
                    {
                        trayIcon.ShowBalloonTip(4000, AppTitle, "Port2FA läuft weiter im Infobereich. Zum Beenden: Rechtsklick auf das Symbol → Beenden.", ToolTipIcon.Info);
                    }
                    catch
                    {
                    }
                }
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (IsDesignTime)
            {
                base.OnFormClosed(e);
                return;
            }
            try
            {
                NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
                SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                timerAuto.Stop();
                timerDebounce.Stop();
                timerRetry.Stop();
                trayIcon.Visible = false;
                trayIcon.Icon = null;
                Icon = null;
                if (_iconGray != null) { _iconGray.Dispose(); _iconGray = null; }
                if (_iconGreen != null) { _iconGreen.Dispose(); _iconGreen = null; }
                if (_iconRed != null) { _iconRed.Dispose(); _iconRed = null; }
            }
            catch
            {
            }
            base.OnFormClosed(e);
        }

        private void ExitApplication()
        {
            _exiting = true;
            try
            {
                trayIcon.Visible = false;
            }
            catch
            {
            }
            Application.Exit();
        }

        public void ShowMainWindow()
        {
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

        /// <summary>Wird vom Einzelinstanz-Kanal aus einem anderen Thread gerufen.</summary>
        public void HandleExternalMessage(string line)
        {
            BeginInvokeSafe(() =>
            {
                try
                {
                    if (line.StartsWith("IMPORT\t", StringComparison.Ordinal))
                    {
                        ShowMainWindow();
                        ImportFromArgument(line.Substring(7));
                    }
                    else
                    {
                        ShowMainWindow();
                    }
                }
                catch (Exception ex)
                {
                    SetStatusLine("Fehler: " + ex.Message, StatusKind.Bad);
                }
            });
        }

        private void StartUp()
        {
            try
            {
                string problem = "";
                ClientConfig cfg;
                try
                {
                    cfg = ClientStore.Load(out problem);
                }
                catch (Exception ex)
                {
                    cfg = new ClientConfig();
                    problem = "Die Konfiguration konnte nicht gelesen werden: " + ex.Message;
                }
                ApplyConfigToControls(cfg);
                if (cfg.Settings.StartWithWindows && !StartupRegistry.IsCurrent())
                {
                    try
                    {
                        StartupRegistry.SetEnabled(true);
                    }
                    catch
                    {
                    }
                }
                RefreshList();

                NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
                SystemEvents.PowerModeChanged += OnPowerModeChanged;

                if (problem.Length > 0)
                {
                    MessageBox.Show(this, problem, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (_initialImport.Length > 0) ImportFromArgument(_initialImport);
                if (cfg.Settings.AutoKnock) StartKnock(null, true);
            }
            catch (Exception ex)
            {
                SetStatusLine("Startfehler: " + ex.Message, StatusKind.Bad);
            }
        }

        #endregion

        #region Einstellungen

        private void ApplyConfigToControls(ClientConfig cfg)
        {
            _loading = true;
            try
            {
                chkAuto.Checked = cfg.Settings.AutoKnock;
                numInterval.Value = Math.Max(numInterval.Minimum, Math.Min(numInterval.Maximum, cfg.Settings.IntervalMinutes));
                chkStart.Checked = StartupRegistry.IsEnabled();
            }
            finally
            {
                _loading = false;
            }
            ApplyTimer();
        }

        private void ApplyTimer()
        {
            timerAuto.Stop();
            timerAuto.Interval = (int)numInterval.Value * 60 * 1000;
            numInterval.Enabled = chkAuto.Checked;
            if (chkAuto.Checked) timerAuto.Start();
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            bool auto = chkAuto.Checked;
            int minutes = (int)numInterval.Value;
            try
            {
                ClientStore.Update(cfg =>
                {
                    cfg.Settings.AutoKnock = auto;
                    cfg.Settings.IntervalMinutes = minutes;
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Die Einstellungen konnten nicht gespeichert werden: " + ex.Message, AppTitle,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            ApplyTimer();
            if (ReferenceEquals(sender, chkAuto) && auto) StartKnock(null, true);
        }

        private void OnStartWithWindowsChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            bool want = chkStart.Checked;
            try
            {
                StartupRegistry.SetEnabled(want);
                ClientStore.Update(cfg => cfg.Settings.StartWithWindows = want);
            }
            catch (Exception ex)
            {
                _loading = true;
                chkStart.Checked = !want;
                _loading = false;
                MessageBox.Show(this, "Der Autostart konnte nicht geändert werden: " + ex.Message, AppTitle,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        #endregion

        #region Liste

        private List<string> SelectedKeys()
        {
            var keys = new List<string>();
            foreach (ListViewItem it in lstAccess.SelectedItems)
            {
                keys.Add((string)it.Tag);
            }
            return keys;
        }

        private void RefreshList()
        {
            ClientConfig cfg;
            try
            {
                cfg = ClientStore.Load(out _);
            }
            catch (Exception ex)
            {
                SetStatusLine("Konfiguration nicht lesbar: " + ex.Message, StatusKind.Bad);
                return;
            }

            List<string> selected = SelectedKeys();
            int good = 0, bad = 0;
            lstAccess.BeginUpdate();
            try
            {
                lstAccess.Items.Clear();
                foreach (AccessEntry e in cfg.Entries)
                {
                    string key = e.Key();
                    string text;
                    StatusKind kind = StatusKind.Neutral;
                    if (_busy.Contains(key))
                    {
                        text = "Klopfe an …";
                    }
                    else if (_overlay.TryGetValue(key, out KnockReport rep))
                    {
                        text = rep.StatusText;
                        kind = StatusKind.Bad;
                    }
                    else
                    {
                        if (StatusInfo.TryParseOutcome(e.LastOutcome, out KnockOutcome outcome))
                        {
                            kind = StatusInfo.KindOf(outcome);
                            text = e.LastStatus.Length > 0 ? e.LastStatus : StatusInfo.PlainText(outcome, "", "");
                        }
                        else
                        {
                            text = e.LastStatus.Length > 0 ? e.LastStatus : "Noch nicht freigeschaltet";
                        }
                    }
                    if (kind == StatusKind.Good) good++;
                    if (kind == StatusKind.Bad || kind == StatusKind.Warn) bad++;

                    string last = "–";
                    if (e.LastKnockUtc.Year > 2000) last = e.LastKnockUtc.ToLocalTime().ToString("g");
                    var it = new ListViewItem(e.Name) { Tag = key, UseItemStyleForSubItems = false };
                    it.SubItems.Add(CliMode.ServerText(e));
                    ListViewItem.ListViewSubItem st = it.SubItems.Add(StatusInfo.Symbol(kind) + " " + text);
                    st.ForeColor = StatusInfo.ColorOf(kind);
                    it.SubItems.Add(last);
                    it.Selected = selected.Contains(key);
                    lstAccess.Items.Add(it);
                }
                _totalCount = cfg.Entries.Count;
                _okCount = good;
            }
            finally
            {
                lstAccess.EndUpdate();
            }
            UpdateTray(good, bad, cfg.Entries.Count);
            UpdateButtons();
        }

        private void UpdateTray(int good, int bad, int total)
        {
            try
            {
                Icon ic = _iconGray;
                string tip = AppTitle;
                if (total > 0)
                {
                    if (bad > 0)
                    {
                        ic = _iconRed;
                    }
                    else if (good == total)
                    {
                        ic = _iconGreen;
                    }
                    tip = "Port2FA – " + good.ToString() + " von " + total.ToString() + " freigeschaltet";
                }
                if (ic != null && !ReferenceEquals(trayIcon.Icon, ic)) trayIcon.Icon = ic;
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                trayIcon.Text = tip;
            }
            catch
            {
            }
        }

        private void UpdateButtons()
        {
            btnKnock.Enabled = (Volatile.Read(ref _running) == 0);
        }

        private void SetStatusLine(string text, StatusKind kind)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = StatusInfo.ColorOf(kind);
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                RemoveSelected();
            }
        }

        private void OnRemoveClick(object sender, EventArgs e)
        {
            RemoveSelected();
        }

        private void RemoveSelected()
        {
            List<string> keys = SelectedKeys();
            if (keys.Count == 0)
            {
                MessageBox.Show(this, "Bitte zuerst einen Zugang in der Liste auswählen.", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string q = (keys.Count == 1 ? "Diesen Zugang" : keys.Count.ToString() + " Zugänge") +
                " entfernen?\r\n\r\n" +
                "Das gespeicherte Geheimnis wird gelöscht. Auf dem Server bleibt der Zugang bestehen; ohne Geheimnis kann dieses Gerät aber nicht mehr freischalten.";
            if (MessageBox.Show(this, q, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try
            {
                ClientStore.Update(cfg => cfg.Entries.RemoveAll(x => keys.Contains(x.Key())));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Entfernen fehlgeschlagen: " + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            foreach (string k in keys)
            {
                _overlay.Remove(k);
            }
            RefreshList();
        }

        #endregion

        #region Import

        private void OnImportClick(object sender, EventArgs e)
        {
            ShowImportDialog("");
        }

        private void OnFormDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void OnFormDragDrop(object sender, DragEventArgs e)
        {
            try
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0)
                {
                    string f = files[0];
                    BeginInvokeSafe(() => ImportFromArgument(f));
                }
            }
            catch
            {
            }
        }

        private void ImportFromArgument(string arg)
        {
            if (!ImportHelper.TryResolveArgument(arg, out string text, out string err))
            {
                ShowMainWindow();
                MessageBox.Show(this, err, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ShowImportDialog(text);
        }

        private void ShowImportDialog(string initial)
        {
            if (_importOpen) return;
            _importOpen = true;
            try
            {
                ShowMainWindow();
                using (var dlg = new ImportDialog(initial))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Request != null)
                    {
                        DoImport(dlg.Request);
                    }
                }
            }
            finally
            {
                _importOpen = false;
            }
        }

        private void DoImport(ImportRequest req)
        {
            string key = req.Key();
            try
            {
                if (ImportHelper.Exists(req))
                {
                    string q = "Der Zugang \"" + req.Name + "\" (" + req.Host + ":" + req.Port.ToString() + ", Nr. " + req.LeaseId.ToString() +
                        ") ist schon vorhanden.\r\nSoll das gespeicherte Geheimnis ersetzt werden?";
                    if (MessageBox.Show(this, q, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                }
                ImportHelper.Apply(req);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Der Import ist fehlgeschlagen: " + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                req.Wipe();
            }
            _overlay.Remove(key);
            RefreshList();
            SetStatusLine("Zugang importiert.", StatusKind.Good);
            StartKnock(new List<string> { key }, false);
        }

        #endregion

        #region Klopfen

        private void OnKnockClick(object sender, EventArgs e)
        {
            List<string> keys = SelectedKeys();
            _retryCount = 0;
            StartKnock(keys.Count > 0 ? keys : null, false);
        }

        private void OnAutoTick(object sender, EventArgs e)
        {
            if (chkAuto.Checked) StartKnock(null, true);
        }

        private void OnDebounceTick(object sender, EventArgs e)
        {
            timerDebounce.Stop();
            if (chkAuto.Checked) StartKnock(null, true);
        }

        private void OnRetryTick(object sender, EventArgs e)
        {
            timerRetry.Stop();
            if (chkAuto.Checked) StartKnock(null, true);
        }

        // Diese beiden Ereignisse kommen aus fremden Threads.
        private void OnNetworkAddressChanged(object sender, EventArgs e)
        {
            BeginInvokeSafe(RestartDebounce);
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) BeginInvokeSafe(RestartDebounce);
        }

        private void RestartDebounce()
        {
            timerDebounce.Stop();
            timerDebounce.Start();
        }

        /// <summary>Startet einen Klopf-Lauf im Hintergrund. keys = null: alle Zugaenge. Nie zwei Laeufe gleichzeitig.</summary>
        private void StartKnock(List<string> keys, bool auto)
        {
            if (IsDisposed) return;
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                _rerun = true;   // nach Ende des laufenden Laufs nochmals
                return;
            }
            var entries = new List<AccessEntry>();
            try
            {
                ClientConfig cfg = ClientStore.Load(out _);
                foreach (AccessEntry e in cfg.Entries)
                {
                    if (keys == null || keys.Contains(e.Key())) entries.Add(e.Clone());
                }
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref _running, 0);
                SetStatusLine("Konfiguration nicht lesbar: " + ex.Message, StatusKind.Bad);
                return;
            }
            if (entries.Count == 0)
            {
                Interlocked.Exchange(ref _running, 0);
                if (keys == null) SetStatusLine("Keine Zugänge eingerichtet – zuerst 'Importieren…' wählen.", StatusKind.Neutral);
                return;
            }

            _runHadFailure = false;
            _busy.Clear();
            foreach (AccessEntry e in entries)
            {
                _busy.Add(e.Key());
            }
            SetStatusLine("Klopfe an …", StatusKind.Neutral);
            RefreshList();

            Task.Run(() =>
            {
                try
                {
                    KnockRunner.KnockAll(entries, r => BeginInvokeSafe(() => OnReport(r)));
                }
                catch
                {
                }
                BeginInvokeSafe(OnRunFinished);
            });
        }

        private void OnReport(KnockReport rep)
        {
            _busy.Remove(rep.Key);
            if (!string.IsNullOrEmpty(rep.SaveError))
            {
                _overlay[rep.Key] = rep;
            }
            else
            {
                _overlay.Remove(rep.Key);
            }
            if (!rep.IsSuccess) _runHadFailure = true;
            RefreshList();
            Notify(rep);
        }

        private void Notify(KnockReport rep)
        {
            try
            {
                string name = rep.Name.Length > 0 ? rep.Name : "Zugang";
                if (!string.IsNullOrEmpty(rep.SaveError))
                {
                    trayIcon.ShowBalloonTip(8000, AppTitle, name + ": Neues Geheimnis konnte NICHT gespeichert werden!", ToolTipIcon.Error);
                    if (!_alertOpen)
                    {
                        _alertOpen = true;
                        try
                        {
                            MessageBox.Show(this, "Für den Zugang \"" + name + "\" wurde ein neues Geheimnis empfangen, es konnte aber NICHT gespeichert werden:\r\n\r\n" +
                                            rep.SaveError + "\r\n\r\n" +
                                            "Der Server liefert es beim nächsten Klopfen erneut. Bitte Speicherplatz und Zugriffsrechte für " +
                                            ClientStore.FilePath + " prüfen.",
                                            AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        finally
                        {
                            _alertOpen = false;
                        }
                    }
                }
                else if (rep.NewIp)
                {
                    trayIcon.ShowBalloonTip(5000, AppTitle, name + ": freigeschaltet (neue IP).", ToolTipIcon.Info);
                }
                else if (!rep.IsSuccess)
                {
                    bool prevBad = StatusInfo.TryParseOutcome(rep.PreviousOutcome, out KnockOutcome prevOutcome) && !StatusInfo.IsSuccess(prevOutcome);
                    if (!prevBad)
                    {
                        string t = name + ": " + rep.StatusText;
                        if (t.Length > 250) t = t.Substring(0, 250);
                        trayIcon.ShowBalloonTip(6000, AppTitle, t, ToolTipIcon.Warning);
                    }
                }
            }
            catch
            {
            }
        }

        private void OnRunFinished()
        {
            _busy.Clear();
            bool failed = _runHadFailure;
            Interlocked.Exchange(ref _running, 0);
            RefreshList();
            SetStatusLine("Letzter Lauf: " + DateTime.Now.ToString("T") + " – " + _okCount.ToString() + " von " + _totalCount.ToString() + " freigeschaltet.",
                          _okCount == _totalCount && !failed ? StatusKind.Good : StatusKind.Warn);

            if (_rerun)
            {
                _rerun = false;
                StartKnock(null, true);
                return;
            }
            // Nach Fehlern (z. B. Netzwerk noch nicht bereit) im Auto-Modus bald erneut versuchen.
            if (failed && chkAuto.Checked && _retryCount < MaxRetries)
            {
                _retryCount++;
                timerRetry.Stop();
                timerRetry.Start();
            }
            else if (!failed)
            {
                _retryCount = 0;
            }
        }

        #endregion
    }
}
