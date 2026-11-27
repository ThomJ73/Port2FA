using System;
using System.ComponentModel;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Client
{
    /// <summary>Dialog zum Importieren eines Zugangs (Link einfuegen, Zwischenablage, .p2fa-Datei).</summary>
    public partial class ImportDialog : Form
    {
        private readonly string _initialText = "";
        private bool _nameEdited;
        private bool _settingName;
        private ImportRequest _req;
        private ImportRequest _result;

        /// <summary>Das Ergebnis nach DialogResult.OK (enthaelt das Geheimnis im Speicher).</summary>
        public ImportRequest Request => _result;

        public ImportDialog()
        {
            InitializeComponent();
        }

        public ImportDialog(string initialText) : this()
        {
            _initialText = initialText ?? "";

            txtLink.TextChanged += OnLinkChanged;
            txtName.TextChanged += OnNameChanged;
            btnPaste.Click += OnPasteClick;
            btnFile.Click += OnFileClick;
            btnOk.Click += OnOkClick;
        }

        private bool IsDesignTime => DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime;

        protected override void SetVisibleCore(bool value)
        {
            if (IsDesignTime)
            {
                base.SetVisibleCore(value);
                return;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (IsDesignTime) return;
        }

        protected override void OnLoad(EventArgs e)
        {
            if (IsDesignTime) return;
            base.OnLoad(e);
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            Text = I18n.T("Import Access", "Zugang importieren");
            lblLinkPrompt.Text = I18n.T("Paste access link (p2fa2://…) or choose a file:", "Zugangs-Link (p2fa2://…) einfügen oder Datei wählen:");
            btnPaste.Text = I18n.T("Paste", "Einfügen");
            btnFile.Text = I18n.T("File…", "Datei…");
            lblInfo.Text = I18n.T("The link is hidden for security reasons.", "Der Link wird aus Sicherheitsgründen verdeckt angezeigt.");
            lblNamePrompt.Text = I18n.T("Display name:", "Anzeigename:");
            btnOk.Text = I18n.T("Import", "Importieren");
            btnCancel.Text = I18n.T("Cancel", "Abbrechen");
        }

        protected override void OnShown(EventArgs e)
        {
            if (IsDesignTime) return;
            base.OnShown(e);
            if (_initialText.Length > 0)
            {
                txtLink.Text = _initialText;
            }
            else
            {
                TryTakeFromClipboard(true);
            }
            txtLink.Focus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsDesignTime)
            {
                base.OnFormClosing(e);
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
            if (_req != null) _req.Wipe();
            base.OnFormClosed(e);
        }

        private bool TryTakeFromClipboard(bool auto)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string t = Clipboard.GetText();
                    if (ImportHelper.LooksLikeLink(t))
                    {
                        txtLink.Text = t.Trim();
                        if (auto) SetInfo(I18n.T("Link taken from clipboard. ", "Link aus der Zwischenablage übernommen. ") + lblInfo.Text, StatusKind.Neutral);
                        return true;
                    }
                }
            }
            catch
            {
            }
            if (!auto) SetInfo(I18n.T("No Port2FA link found in clipboard.", "In der Zwischenablage ist kein Port2FA-Link."), StatusKind.Warn);
            return false;
        }

        private void SetInfo(string text, StatusKind kind)
        {
            lblInfo.Text = text;
            lblInfo.ForeColor = StatusInfo.ColorOf(kind);
        }

        private void OnLinkChanged(object sender, EventArgs e)
        {
            if (_req != null) _req.Wipe();
            _req = null;
            btnOk.Enabled = false;
            string text = txtLink.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                SetInfo(I18n.T("The link is hidden for security reasons.", "Der Link wird aus Sicherheitsgründen verdeckt angezeigt."), StatusKind.Neutral);
                return;
            }
            if (ImportHelper.TryParseLink(text, out ImportRequest req, out string err))
            {
                _req = req;
                string h = req.Host.Contains(":") ? "[" + req.Host + "]" : req.Host;
                SetInfo(string.Format(
                    I18n.T("Recognized: {0} – {1}:{2} (Access ID {3})", "Erkannt: {0} – {1}:{2} (Zugang Nr. {3})"),
                    req.Name, h, req.Port, req.LeaseId), StatusKind.Good);
                if (!_nameEdited)
                {
                    _settingName = true;
                    txtName.Text = req.Name;
                    _settingName = false;
                }
                btnOk.Enabled = true;
            }
            else
            {
                SetInfo(err, StatusKind.Bad);
            }
        }

        private void OnNameChanged(object sender, EventArgs e)
        {
            if (!_settingName) _nameEdited = true;
        }

        private void OnPasteClick(object sender, EventArgs e)
        {
            TryTakeFromClipboard(false);
        }

        private void OnFileClick(object sender, EventArgs e)
        {
            try
            {
                using (var dlg = new OpenFileDialog
                {
                    Title = I18n.T("Select access file", "Zugangsdatei wählen"),
                    Filter = I18n.T("Port2FA Access (*.p2fa)|*.p2fa|All Files (*.*)|*.*", "Port2FA-Zugang (*.p2fa)|*.p2fa|Alle Dateien (*.*)|*.*"),
                    CheckFileExists = true
                })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    if (ImportHelper.TryReadFirstLine(dlg.FileName, out string line, out string err))
                    {
                        txtLink.Text = line;
                    }
                    else
                    {
                        SetInfo(err, StatusKind.Bad);
                    }
                }
            }
            catch (Exception ex)
            {
                SetInfo(I18n.T("File could not be selected: ", "Datei konnte nicht gewählt werden: ") + ex.Message, StatusKind.Bad);
            }
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            if (_req == null) return;
            _req.Name = ImportHelper.SanitizeName(txtName.Text, _req.Host);
            // Link aus der Zwischenablage entfernen, falls er dort noch liegt (enthaelt das Geheimnis).
            try
            {
                if (Clipboard.ContainsText() && string.Equals(Clipboard.GetText().Trim(), txtLink.Text.Trim(), StringComparison.Ordinal))
                {
                    Clipboard.Clear();
                }
            }
            catch
            {
            }
            _result = _req;
            _req = null;
            txtLink.Text = "";
            DialogResult = DialogResult.OK;
        }
    }
}
