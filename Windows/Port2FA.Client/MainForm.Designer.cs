namespace Port2FA.Client
{
    partial class MainForm
    {
        /// <summary>
        /// Erforderliche Designervariable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Verwendete Ressourcen bereinigen.
        /// </summary>
        /// <param name="disposing">True, wenn verwaltete Ressourcen gelöscht werden sollen; andernfalls False.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Vom Windows Form-Designer generierter Code

        /// <summary>
        /// Erforderliche Methode für die Designerunterstützung.
        /// Der Inhalt der Methode darf nicht mit dem Code-Editor geändert werden.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.tlMain = new System.Windows.Forms.TableLayoutPanel();
            this.lstAccess = new System.Windows.Forms.ListView();
            this.colName = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colServer = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colStatus = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colLast = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.listMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.miListKnock = new System.Windows.Forms.ToolStripMenuItem();
            this.miListRemove = new System.Windows.Forms.ToolStripMenuItem();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnKnock = new System.Windows.Forms.Button();
            this.btnImport = new System.Windows.Forms.Button();
            this.btnRemove = new System.Windows.Forms.Button();
            this.flpSettings = new System.Windows.Forms.FlowLayoutPanel();
            this.chkAuto = new System.Windows.Forms.CheckBox();
            this.numInterval = new System.Windows.Forms.NumericUpDown();
            this.lblMinutes = new System.Windows.Forms.Label();
            this.chkStart = new System.Windows.Forms.CheckBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.trayIcon = new System.Windows.Forms.NotifyIcon(this.components);
            this.trayMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.miTrayOpen = new System.Windows.Forms.ToolStripMenuItem();
            this.miTrayKnock = new System.Windows.Forms.ToolStripMenuItem();
            this.miTraySep = new System.Windows.Forms.ToolStripSeparator();
            this.miTrayExit = new System.Windows.Forms.ToolStripMenuItem();
            this.timerAuto = new System.Windows.Forms.Timer(this.components);
            this.timerDebounce = new System.Windows.Forms.Timer(this.components);
            this.timerRetry = new System.Windows.Forms.Timer(this.components);
            this.tlMain.SuspendLayout();
            this.listMenu.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.flpSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numInterval)).BeginInit();
            this.trayMenu.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlMain
            // 
            this.tlMain.ColumnCount = 1;
            this.tlMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlMain.Controls.Add(this.lstAccess, 0, 0);
            this.tlMain.Controls.Add(this.flpButtons, 0, 1);
            this.tlMain.Controls.Add(this.flpSettings, 0, 2);
            this.tlMain.Controls.Add(this.lblStatus, 0, 3);
            this.tlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlMain.Location = new System.Drawing.Point(0, 0);
            this.tlMain.Name = "tlMain";
            this.tlMain.Padding = new System.Windows.Forms.Padding(10);
            this.tlMain.RowCount = 4;
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.Size = new System.Drawing.Size(780, 440);
            this.tlMain.TabIndex = 0;
            // 
            // lstAccess
            // 
            this.lstAccess.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colName,
            this.colServer,
            this.colStatus,
            this.colLast});
            this.lstAccess.ContextMenuStrip = this.listMenu;
            this.lstAccess.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstAccess.FullRowSelect = true;
            this.lstAccess.GridLines = true;
            this.lstAccess.HideSelection = false;
            this.lstAccess.Location = new System.Drawing.Point(13, 13);
            this.lstAccess.Name = "lstAccess";
            this.lstAccess.Size = new System.Drawing.Size(754, 315);
            this.lstAccess.TabIndex = 0;
            this.lstAccess.UseCompatibleStateImageBehavior = false;
            this.lstAccess.View = System.Windows.Forms.View.Details;
            // 
            // colName
            // 
            this.colName.Text = "Name";
            this.colName.Width = 160;
            // 
            // colServer
            // 
            this.colServer.Text = "Server:Port";
            this.colServer.Width = 170;
            // 
            // colStatus
            // 
            this.colStatus.Text = "Status";
            this.colStatus.Width = 290;
            // 
            // colLast
            // 
            this.colLast.Text = "Zuletzt";
            this.colLast.Width = 130;
            // 
            // listMenu
            // 
            this.listMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miListKnock,
            this.miListRemove});
            this.listMenu.Name = "listMenu";
            this.listMenu.Size = new System.Drawing.Size(166, 48);
            // 
            // miListKnock
            // 
            this.miListKnock.Name = "miListKnock";
            this.miListKnock.Size = new System.Drawing.Size(165, 22);
            this.miListKnock.Text = "Jetzt freischalten";
            // 
            // miListRemove
            // 
            this.miListRemove.Name = "miListRemove";
            this.miListRemove.Size = new System.Drawing.Size(165, 22);
            this.miListRemove.Text = "Entfernen";
            // 
            // flpButtons
            // 
            this.flpButtons.AutoSize = true;
            this.flpButtons.Controls.Add(this.btnKnock);
            this.flpButtons.Controls.Add(this.btnImport);
            this.flpButtons.Controls.Add(this.btnRemove);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.Location = new System.Drawing.Point(10, 339);
            this.flpButtons.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(760, 31);
            this.flpButtons.TabIndex = 1;
            // 
            // btnKnock
            // 
            this.btnKnock.AutoSize = true;
            this.btnKnock.Location = new System.Drawing.Point(3, 3);
            this.btnKnock.Name = "btnKnock";
            this.btnKnock.Size = new System.Drawing.Size(110, 25);
            this.btnKnock.TabIndex = 0;
            this.btnKnock.Text = "Jetzt freischalten";
            this.btnKnock.UseVisualStyleBackColor = true;
            // 
            // btnImport
            // 
            this.btnImport.AutoSize = true;
            this.btnImport.Location = new System.Drawing.Point(119, 3);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(92, 25);
            this.btnImport.TabIndex = 1;
            this.btnImport.Text = "Importieren…";
            this.btnImport.UseVisualStyleBackColor = true;
            // 
            // btnRemove
            // 
            this.btnRemove.AutoSize = true;
            this.btnRemove.Location = new System.Drawing.Point(217, 3);
            this.btnRemove.Name = "btnRemove";
            this.btnRemove.Size = new System.Drawing.Size(75, 25);
            this.btnRemove.TabIndex = 2;
            this.btnRemove.Text = "Entfernen";
            this.btnRemove.UseVisualStyleBackColor = true;
            // 
            // flpSettings
            // 
            this.flpSettings.AutoSize = true;
            this.flpSettings.Controls.Add(this.chkAuto);
            this.flpSettings.Controls.Add(this.numInterval);
            this.flpSettings.Controls.Add(this.lblMinutes);
            this.flpSettings.Controls.Add(this.chkStart);
            this.flpSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpSettings.Location = new System.Drawing.Point(10, 374);
            this.flpSettings.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.flpSettings.Name = "flpSettings";
            this.flpSettings.Size = new System.Drawing.Size(760, 29);
            this.flpSettings.TabIndex = 2;
            // 
            // chkAuto
            // 
            this.chkAuto.AutoSize = true;
            this.chkAuto.Location = new System.Drawing.Point(3, 6);
            this.chkAuto.Margin = new System.Windows.Forms.Padding(3, 6, 0, 3);
            this.chkAuto.Name = "chkAuto";
            this.chkAuto.Size = new System.Drawing.Size(179, 19);
            this.chkAuto.TabIndex = 0;
            this.chkAuto.Text = "Automatisch freischalten, alle";
            this.chkAuto.UseVisualStyleBackColor = true;
            // 
            // numInterval
            // 
            this.numInterval.Location = new System.Drawing.Point(185, 3);
            this.numInterval.Maximum = new decimal(new int[] {
            1440,
            0,
            0,
            0});
            this.numInterval.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numInterval.Name = "numInterval";
            this.numInterval.Size = new System.Drawing.Size(60, 23);
            this.numInterval.TabIndex = 1;
            this.numInterval.Value = new decimal(new int[] {
            10,
            0,
            0,
            0});
            // 
            // lblMinutes
            // 
            this.lblMinutes.AutoSize = true;
            this.lblMinutes.Location = new System.Drawing.Point(251, 8);
            this.lblMinutes.Margin = new System.Windows.Forms.Padding(3, 8, 12, 3);
            this.lblMinutes.Name = "lblMinutes";
            this.lblMinutes.Size = new System.Drawing.Size(201, 15);
            this.lblMinutes.TabIndex = 2;
            this.lblMinutes.Text = "Minuten (und bei Netzwerkänderung)";
            // 
            // chkStart
            // 
            this.chkStart.AutoSize = true;
            this.chkStart.Location = new System.Drawing.Point(476, 6);
            this.chkStart.Margin = new System.Windows.Forms.Padding(12, 6, 0, 3);
            this.chkStart.Name = "chkStart";
            this.chkStart.Size = new System.Drawing.Size(134, 19);
            this.chkStart.TabIndex = 3;
            this.chkStart.Text = "Mit Windows starten";
            this.chkStart.UseVisualStyleBackColor = true;
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblStatus.ForeColor = System.Drawing.Color.DimGray;
            this.lblStatus.Location = new System.Drawing.Point(10, 409);
            this.lblStatus.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(760, 21);
            this.lblStatus.TabIndex = 3;
            this.lblStatus.Text = "Bereit.";
            // 
            // trayIcon
            // 
            this.trayIcon.ContextMenuStrip = this.trayMenu;
            this.trayIcon.Text = "Port2FA Client";
            // 
            // trayMenu
            // 
            this.trayMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miTrayOpen,
            this.miTrayKnock,
            this.miTraySep,
            this.miTrayExit});
            this.trayMenu.Name = "trayMenu";
            this.trayMenu.Size = new System.Drawing.Size(166, 76);
            // 
            // miTrayOpen
            // 
            this.miTrayOpen.Name = "miTrayOpen";
            this.miTrayOpen.Size = new System.Drawing.Size(165, 22);
            this.miTrayOpen.Text = "Öffnen";
            // 
            // miTrayKnock
            // 
            this.miTrayKnock.Name = "miTrayKnock";
            this.miTrayKnock.Size = new System.Drawing.Size(165, 22);
            this.miTrayKnock.Text = "Jetzt freischalten";
            // 
            // miTraySep
            // 
            this.miTraySep.Name = "miTraySep";
            this.miTraySep.Size = new System.Drawing.Size(162, 6);
            // 
            // miTrayExit
            // 
            this.miTrayExit.Name = "miTrayExit";
            this.miTrayExit.Size = new System.Drawing.Size(165, 22);
            this.miTrayExit.Text = "Beenden";
            // 
            // timerAuto
            // 
            this.timerAuto.Interval = 600000;
            // 
            // timerDebounce
            // 
            this.timerDebounce.Interval = 3000;
            // 
            // timerRetry
            // 
            this.timerRetry.Interval = 20000;
            // 
            // MainForm
            // 
            this.AllowDrop = true;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(780, 440);
            this.Controls.Add(this.tlMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimumSize = new System.Drawing.Size(660, 380);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Port2FA Client";
            this.tlMain.ResumeLayout(false);
            this.tlMain.PerformLayout();
            this.listMenu.ResumeLayout(false);
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.flpSettings.ResumeLayout(false);
            this.flpSettings.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numInterval)).EndInit();
            this.trayMenu.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlMain;
        private System.Windows.Forms.ListView lstAccess;
        private System.Windows.Forms.ColumnHeader colName;
        private System.Windows.Forms.ColumnHeader colServer;
        private System.Windows.Forms.ColumnHeader colStatus;
        private System.Windows.Forms.ColumnHeader colLast;
        private System.Windows.Forms.ContextMenuStrip listMenu;
        private System.Windows.Forms.ToolStripMenuItem miListKnock;
        private System.Windows.Forms.ToolStripMenuItem miListRemove;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnKnock;
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Button btnRemove;
        private System.Windows.Forms.FlowLayoutPanel flpSettings;
        private System.Windows.Forms.CheckBox chkAuto;
        private System.Windows.Forms.NumericUpDown numInterval;
        private System.Windows.Forms.Label lblMinutes;
        private System.Windows.Forms.CheckBox chkStart;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private System.Windows.Forms.ToolStripMenuItem miTrayOpen;
        private System.Windows.Forms.ToolStripMenuItem miTrayKnock;
        private System.Windows.Forms.ToolStripSeparator miTraySep;
        private System.Windows.Forms.ToolStripMenuItem miTrayExit;
        private System.Windows.Forms.Timer timerAuto;
        private System.Windows.Forms.Timer timerDebounce;
        private System.Windows.Forms.Timer timerRetry;
    }
}
