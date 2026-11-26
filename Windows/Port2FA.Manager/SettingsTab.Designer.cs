namespace Port2FA.Manager
{
    public partial class SettingsTab
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.tlpLayout = new System.Windows.Forms.TableLayoutPanel();
            this.flpTop = new System.Windows.Forms.FlowLayoutPanel();
            this.lblPort = new System.Windows.Forms.Label();
            this.nudPort = new System.Windows.Forms.NumericUpDown();
            this.lblHost = new System.Windows.Forms.Label();
            this.txtHost = new System.Windows.Forms.TextBox();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnAdd = new System.Windows.Forms.Button();
            this.btnRemove = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnDiscard = new System.Windows.Forms.Button();
            this.dgvGates = new System.Windows.Forms.DataGridView();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPorts = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colProtocol = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colAlwaysAllow = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblStatus = new System.Windows.Forms.Label();
            this.lblHelp = new System.Windows.Forms.Label();
            this.tlpLayout.SuspendLayout();
            this.flpTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudPort)).BeginInit();
            this.flpButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvGates)).BeginInit();
            this.SuspendLayout();
            // 
            // tlpLayout
            // 
            this.tlpLayout.ColumnCount = 1;
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.Controls.Add(this.flpTop, 0, 0);
            this.tlpLayout.Controls.Add(this.flpButtons, 0, 1);
            this.tlpLayout.Controls.Add(this.dgvGates, 0, 2);
            this.tlpLayout.Controls.Add(this.lblStatus, 0, 3);
            this.tlpLayout.Controls.Add(this.lblHelp, 0, 4);
            this.tlpLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLayout.Location = new System.Drawing.Point(0, 0);
            this.tlpLayout.Name = "tlpLayout";
            this.tlpLayout.RowCount = 5;
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.Size = new System.Drawing.Size(960, 520);
            this.tlpLayout.TabIndex = 0;
            // 
            // flpTop
            // 
            this.flpTop.AutoSize = true;
            this.flpTop.Controls.Add(this.lblPort);
            this.flpTop.Controls.Add(this.nudPort);
            this.flpTop.Controls.Add(this.lblHost);
            this.flpTop.Controls.Add(this.txtHost);
            this.flpTop.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpTop.Location = new System.Drawing.Point(3, 3);
            this.flpTop.Name = "flpTop";
            this.flpTop.Size = new System.Drawing.Size(954, 29);
            this.flpTop.TabIndex = 0;
            this.flpTop.WrapContents = true;
            // 
            // lblPort
            // 
            this.lblPort.AutoSize = true;
            this.lblPort.Location = new System.Drawing.Point(3, 7);
            this.lblPort.Margin = new System.Windows.Forms.Padding(3, 7, 3, 3);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(102, 15);
            this.lblPort.TabIndex = 0;
            this.lblPort.Text = "Dienstport (UDP):";
            // 
            // nudPort
            // 
            this.nudPort.Location = new System.Drawing.Point(111, 3);
            this.nudPort.Maximum = new decimal(new int[] { 65535, 0, 0, 0 });
            this.nudPort.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudPort.Name = "nudPort";
            this.nudPort.Size = new System.Drawing.Size(90, 23);
            this.nudPort.TabIndex = 1;
            this.nudPort.Value = new decimal(new int[] { 3390, 0, 0, 0 });
            // 
            // lblHost
            // 
            this.lblHost.AutoSize = true;
            this.lblHost.Location = new System.Drawing.Point(224, 7);
            this.lblHost.Margin = new System.Windows.Forms.Padding(20, 7, 3, 3);
            this.lblHost.Name = "lblHost";
            this.lblHost.Size = new System.Drawing.Size(232, 15);
            this.lblHost.TabIndex = 2;
            this.lblHost.Text = "Öffentlicher Servername / IP (PublicHost):";
            // 
            // txtHost
            // 
            this.txtHost.Location = new System.Drawing.Point(462, 3);
            this.txtHost.Name = "txtHost";
            this.txtHost.Size = new System.Drawing.Size(280, 23);
            this.txtHost.TabIndex = 3;
            // 
            // flpButtons
            // 
            this.flpButtons.AutoSize = true;
            this.flpButtons.Controls.Add(this.btnAdd);
            this.flpButtons.Controls.Add(this.btnRemove);
            this.flpButtons.Controls.Add(this.btnSave);
            this.flpButtons.Controls.Add(this.btnDiscard);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.Location = new System.Drawing.Point(3, 38);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(954, 33);
            this.flpButtons.TabIndex = 1;
            this.flpButtons.WrapContents = true;
            // 
            // btnAdd
            // 
            this.btnAdd.AutoSize = true;
            this.btnAdd.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnAdd.Location = new System.Drawing.Point(3, 3);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnAdd.Size = new System.Drawing.Size(120, 27);
            this.btnAdd.TabIndex = 0;
            this.btnAdd.Text = "Gate hinzufügen";
            this.btnAdd.UseVisualStyleBackColor = true;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // btnRemove
            // 
            this.btnRemove.AutoSize = true;
            this.btnRemove.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnRemove.Location = new System.Drawing.Point(129, 3);
            this.btnRemove.Name = "btnRemove";
            this.btnRemove.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnRemove.Size = new System.Drawing.Size(115, 27);
            this.btnRemove.TabIndex = 1;
            this.btnRemove.Text = "Gate entfernen";
            this.btnRemove.UseVisualStyleBackColor = true;
            this.btnRemove.Click += new System.EventHandler(this.btnRemove_Click);
            // 
            // btnSave
            // 
            this.btnSave.AutoSize = true;
            this.btnSave.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnSave.Location = new System.Drawing.Point(250, 3);
            this.btnSave.Name = "btnSave";
            this.btnSave.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnSave.Size = new System.Drawing.Size(85, 27);
            this.btnSave.TabIndex = 2;
            this.btnSave.Text = "Speichern";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // btnDiscard
            // 
            this.btnDiscard.AutoSize = true;
            this.btnDiscard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnDiscard.Location = new System.Drawing.Point(341, 3);
            this.btnDiscard.Name = "btnDiscard";
            this.btnDiscard.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnDiscard.Size = new System.Drawing.Size(155, 27);
            this.btnDiscard.TabIndex = 3;
            this.btnDiscard.Text = "Verwerfen / Neu laden";
            this.btnDiscard.UseVisualStyleBackColor = true;
            this.btnDiscard.Click += new System.EventHandler(this.btnDiscard_Click);
            // 
            // dgvGates
            // 
            this.dgvGates.AllowUserToAddRows = false;
            this.dgvGates.AllowUserToDeleteRows = false;
            this.dgvGates.AllowUserToResizeRows = false;
            this.dgvGates.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvGates.BackgroundColor = System.Drawing.SystemColors.Window;
            this.dgvGates.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvGates.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvGates.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colName,
            this.colPorts,
            this.colProtocol,
            this.colAlwaysAllow});
            this.dgvGates.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvGates.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnKeystrokeOrF2;
            this.dgvGates.Location = new System.Drawing.Point(3, 77);
            this.dgvGates.MultiSelect = false;
            this.dgvGates.Name = "dgvGates";
            this.dgvGates.RowHeadersVisible = false;
            this.dgvGates.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvGates.Size = new System.Drawing.Size(954, 340);
            this.dgvGates.TabIndex = 2;
            this.dgvGates.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.dgvGates_DataError);
            // 
            // colName
            // 
            this.colName.FillWeight = 100F;
            this.colName.HeaderText = "Name";
            this.colName.MaxInputLength = 32;
            this.colName.Name = "Name";
            this.colName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colPorts
            // 
            this.colPorts.FillWeight = 160F;
            this.colPorts.HeaderText = "Ports (z. B. 80,443,8000-8100)";
            this.colPorts.Name = "Ports";
            this.colPorts.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colProtocol
            // 
            this.colProtocol.FillWeight = 60F;
            this.colProtocol.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.colProtocol.HeaderText = "Protokoll";
            this.colProtocol.Items.AddRange(new object[] {
            "TCP",
            "UDP"});
            this.colProtocol.Name = "Protocol";
            this.colProtocol.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colAlwaysAllow
            // 
            this.colAlwaysAllow.FillWeight = 200F;
            this.colAlwaysAllow.HeaderText = "Immer erlaubt (z. B. LocalSubnet; leer = nur Freischaltungen)";
            this.colAlwaysAllow.Name = "AlwaysAllow";
            this.colAlwaysAllow.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(6, 426);
            this.lblStatus.Margin = new System.Windows.Forms.Padding(6);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(0, 15);
            this.lblStatus.TabIndex = 3;
            this.lblStatus.UseMnemonic = false;
            // 
            // lblHelp
            // 
            this.lblHelp.AutoSize = true;
            this.lblHelp.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHelp.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblHelp.Location = new System.Drawing.Point(3, 447);
            this.lblHelp.MaximumSize = new System.Drawing.Size(948, 0);
            this.lblHelp.Name = "lblHelp";
            this.lblHelp.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.lblHelp.Size = new System.Drawing.Size(954, 73);
            this.lblHelp.TabIndex = 4;
            this.lblHelp.Text = "Ein Gate ist eine benannte Port-Gruppe (z. B. RDP = 3389, Web = 443). Jedes Gate bekommt eine eigene Firewall-Regel; seine Ports bleiben geschlossen, bis ein Zugang mit seiner IP freigeschaltet ist. Ports z. B. \"80,443,8000-8100\". Für TCP und UDP bitte zwei Gates anlegen. \"Immer erlaubt\" nennt Adressen, die ohne Freischaltung durchkommen (z. B. LocalSubnet); leer = niemand außer Freischaltungen. B2B-Web-Absicherung: ein Gate mit Port 443 anlegen und für jeden Partner einen Zugang erstellen. Hinweis: Dienstport und Servername stehen in den Bereitstellungs-Links; nach einer Änderung müssen bestehende Clients neu bereitgestellt werden.";
            this.lblHelp.UseMnemonic = false;
            // 
            // SettingsTab
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.tlpLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Name = "SettingsTab";
            this.Size = new System.Drawing.Size(960, 520);
            this.SizeChanged += new System.EventHandler(this.SettingsTab_SizeChanged);
            this.tlpLayout.ResumeLayout(false);
            this.tlpLayout.PerformLayout();
            this.flpTop.ResumeLayout(false);
            this.flpTop.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudPort)).EndInit();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvGates)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLayout;
        private System.Windows.Forms.FlowLayoutPanel flpTop;
        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.NumericUpDown nudPort;
        private System.Windows.Forms.Label lblHost;
        private System.Windows.Forms.TextBox txtHost;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnRemove;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnDiscard;
        private System.Windows.Forms.DataGridView dgvGates;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPorts;
        private System.Windows.Forms.DataGridViewComboBoxColumn colProtocol;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAlwaysAllow;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Label lblHelp;
    }
}
