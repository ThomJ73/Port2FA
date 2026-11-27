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
using Port2FA.Ui;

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
        private bool _hasStatusMessage;
        private DateTime _lastRunTime;
        private bool _lastRunFailed;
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
            btnLanguage.Click += btnLanguage_Click;
            chkAuto.CheckedChanged += OnSettingsChanged;
            numInterval.ValueChanged += OnSettingsChanged;
            chkStart.CheckedChanged += OnStartWithWindowsChanged;

            miTrayOpen.Click += (s, e) => ShowMainWindow();
            miTrayExit.Click += (s, e) => ExitApplication();
            trayIcon.MouseClick += OnTrayMouseClick;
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
            I18n.LanguageChanged -= OnLanguageChanged;
            I18n.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();
        }

        private void btnLanguage_Click(object sender, EventArgs e)
        {
            LanguageMenu.ShowPopup(btnLanguage);
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvokeSafe(ApplyLanguage);
                return;
            }
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            colName.Text = I18n.T("Name", "Name");
            colServer.Text = I18n.T("Server:Port", "Server:Port");
            colStatus.Text = I18n.T("Status", "Status");
            colLast.Text = I18n.T("Last", "Zuletzt");

            btnKnock.Text = I18n.T("Unlock now", "Jetzt freischalten");
            btnImport.Text = I18n.T("Import…", "Importieren…");
            btnRemove.Text = I18n.T("Remove", "Entfernen");

            chkAuto.Text = I18n.T("Auto unlock, every", "Automatisch freischalten, alle");
            lblMinutes.Text = I18n.T("min (and on network change)", "Min. (und bei Netzwerkänderung)");
            chkStart.Text = I18n.T("Start with Windows", "Mit Windows starten");

            miListKnock.Text = I18n.T("Unlock now", "Jetzt freischalten");
            miListRemove.Text = I18n.T("Remove", "Entfernen");
            miTrayOpen.Text = I18n.T("Open", "Öffnen");
            miTrayExit.Text = I18n.T("Exit", "Beenden");

            LanguageMenu.ApplyButton(btnLanguage);

            if (_lastRunTime != DateTime.MinValue)
            {
                SetStatusLine(
                    string.Format(
                        I18n.T("Last run: {0} – {1} of {2} unlocked.", "Letzter Lauf: {0} – {1} von {2} freigeschaltet."),
                        _lastRunTime.ToString("T"), _okCount, _totalCount),
                    _okCount == _totalCount && !_lastRunFailed ? StatusKind.Good : StatusKind.Warn);
            }
            else if (!_hasStatusMessage)
            {
                lblStatus.Text = I18n.T("Ready.", "Bereit.");
            }

            if (_started)
            {
                RefreshList();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            if (IsDesignTime) return;
            base.OnShown(e);
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowMainWindow();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsDesignTime)
            {
                base.OnFormClosing(e);
                return;
            }
            bool keepInTray = chkAuto.Checked || chkStart.Checked;
            if (!_exiting && e.CloseReason == CloseReason.UserClosing && keepInTray)
            {
                e.Cancel = true;
                Hide();
                if (!_hintShown)
                {
                    _hintShown = true;
                    try
                    {
                        trayIcon.ShowBalloonTip(4000, AppTitle,
                            I18n.T("Port2FA keeps running in the system tray. To exit: right-click the tray icon → Exit.",
                                   "Port2FA läuft weiter im Infobereich. Zum Beenden: Rechtsklick auf das Symbol → Beenden."),
                            ToolTipIcon.Info);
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
                I18n.LanguageChanged -= OnLanguageChanged;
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
                    SetStatusLine(I18n.T("Error: ", "Fehler: ") + ex.Message, StatusKind.Bad);
                }
            });
        }

        private void StartUp()
        {
            try
            {
                ApplyLanguage();
                string problem = "";
                ClientConfig cfg;
                try
                {
                    cfg = ClientStore.Load(out problem);
                }
                catch (Exception ex)
                {
                    cfg = new ClientConfig();
                    problem = I18n.T("The configuration could not be read: ", "Die Konfiguration konnte nicht gelesen werden: ") + ex.Message;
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
                SetStatusLine(I18n.T("Startup error: ", "Startfehler: ") + ex.Message, StatusKind.Bad);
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
                MessageBox.Show(this, I18n.T("Settings could not be saved: ", "Die Einstellungen konnten nicht gespeichert werden: ") + ex.Message, AppTitle,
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
                MessageBox.Show(this, I18n.T("Autostart could not be changed: ", "Der Autostart konnte nicht geändert werden: ") + ex.Message, AppTitle,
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
                SetStatusLine(I18n.T("Configuration unreadable: ", "Konfiguration nicht lesbar: ") + ex.Message, StatusKind.Bad);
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
                        text = I18n.T("Unlocking…", "Klopfe an …");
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
                            text = outcome != KnockOutcome.Error
                                ? StatusInfo.PlainText(outcome, "", "")
                                : (e.LastStatus.Length > 0 ? e.LastStatus : StatusInfo.PlainText(outcome, "", ""));
                        }
                        else
                        {
                            text = I18n.T("Not yet unlocked", "Noch nicht freigeschaltet");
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
                    tip = string.Format(I18n.T("Port2FA – {0} of {1} unlocked", "Port2FA – {0} von {1} freigeschaltet"), good, total);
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
            _hasStatusMessage = true;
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
                MessageBox.Show(this, I18n.T("Please select an access entry in the list first.", "Bitte zuerst einen Zugang in der Liste auswählen."), AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string q = (keys.Count == 1
                ? I18n.T("Remove this access entry?", "Diesen Zugang entfernen?")
                : string.Format(I18n.T("Remove {0} access entries?", "{0} Zugänge entfernen?"), keys.Count)) +
                "\r\n\r\n" +
                I18n.T("The stored secret will be deleted. The access entry remains on the server, but without the secret this device can no longer unlock it.",
                       "Das gespeicherte Geheimnis wird gelöscht. Auf dem Server bleibt der Zugang bestehen; ohne Geheimnis kann dieses Gerät aber nicht mehr freischalten.");
            if (MessageBox.Show(this, q, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try
            {
                ClientStore.Update(cfg => cfg.Entries.RemoveAll(x => keys.Contains(x.Key())));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, I18n.T("Removal failed: ", "Entfernen fehlgeschlagen: ") + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    string q = string.Format(
                        I18n.T("The access entry \"{0}\" ({1}:{2}, ID {3}) already exists.\r\nDo you want to replace the stored secret?",
                               "Der Zugang \"{0}\" ({1}:{2}, Nr. {3}) ist schon vorhanden.\r\nSoll das gespeicherte Geheimnis ersetzt werden?"),
                        req.Name, req.Host, req.Port, req.LeaseId);
                    if (MessageBox.Show(this, q, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                }
                ImportHelper.Apply(req);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, I18n.T("Import failed: ", "Der Import ist fehlgeschlagen: ") + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                req.Wipe();
            }
            _overlay.Remove(key);
            RefreshList();
            SetStatusLine(I18n.T("Access entry imported.", "Zugang importiert."), StatusKind.Good);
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
                _lastRunTime = DateTime.MinValue;
                SetStatusLine(I18n.T("Configuration unreadable: ", "Konfiguration nicht lesbar: ") + ex.Message, StatusKind.Bad);
                return;
            }
            if (entries.Count == 0)
            {
                Interlocked.Exchange(ref _running, 0);
                _lastRunTime = DateTime.MinValue;
                if (keys == null) SetStatusLine(I18n.T("No access entries configured – choose 'Import…' first.", "Keine Zugänge eingerichtet – zuerst 'Importieren…' wählen."), StatusKind.Neutral);
                return;
            }

            _runHadFailure = false;
            _lastRunTime = DateTime.MinValue;
            _busy.Clear();
            foreach (AccessEntry e in entries)
            {
                _busy.Add(e.Key());
            }
            SetStatusLine(I18n.T("Unlocking…", "Klopfe an …"), StatusKind.Neutral);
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
                string name = rep.Name.Length > 0 ? rep.Name : I18n.T("Access", "Zugang");
                if (!string.IsNullOrEmpty(rep.SaveError))
                {
                    trayIcon.ShowBalloonTip(8000, AppTitle, name + I18n.T(": New secret could NOT be saved!", ": Neues Geheimnis konnte NICHT gespeichert werden!"), ToolTipIcon.Error);
                    if (!_alertOpen)
                    {
                        _alertOpen = true;
                        try
                        {
                            MessageBox.Show(this,
                                string.Format(
                                    I18n.T("A new secret was received for \"{0}\", but it could NOT be saved:\r\n\r\n{1}\r\n\r\nThe server will send it again on the next unlock attempt. Please check disk space and permissions for {2}.",
                                           "Für den Zugang \"{0}\" wurde ein neues Geheimnis empfangen, es konnte aber NICHT gespeichert werden:\r\n\r\n{1}\r\n\r\nDer Server liefert es beim nächsten Klopfen erneut. Bitte Speicherplatz und Zugriffsrechte für {2} prüfen."),
                                    name, rep.SaveError, ClientStore.FilePath),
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
                    trayIcon.ShowBalloonTip(5000, AppTitle, name + I18n.T(": unlocked (new IP).", ": freigeschaltet (neue IP)."), ToolTipIcon.Info);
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
            _lastRunTime = DateTime.Now;
            _lastRunFailed = failed;
            SetStatusLine(
                string.Format(
                    I18n.T("Last run: {0} – {1} of {2} unlocked.", "Letzter Lauf: {0} – {1} von {2} freigeschaltet."),
                    _lastRunTime.ToString("T"), _okCount, _totalCount),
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
