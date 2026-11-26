namespace Port2FA.Manager
{
    public partial class LeasesTab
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
            this.components = new System.ComponentModel.Container();
            this.tlpLayout = new System.Windows.Forms.TableLayoutPanel();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnNew = new System.Windows.Forms.Button();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnRevoke = new System.Windows.Forms.Button();
            this.btnRegen = new System.Windows.Forms.Button();
            this.btnDelete = new System.Windows.Forms.Button();
            this.dgvLeases = new System.Windows.Forms.DataGridView();
            this.colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAktiv = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colGates = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIp = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLastSeen = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colKnocks = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIpChanges = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblStatus = new System.Windows.Forms.Label();
            this.tmrRefresh = new System.Windows.Forms.Timer(this.components);
            this.tlpLayout.SuspendLayout();
            this.flpButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLeases)).BeginInit();
            this.SuspendLayout();
            // 
            // tlpLayout
            // 
            this.tlpLayout.ColumnCount = 1;
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.Controls.Add(this.flpButtons, 0, 0);
            this.tlpLayout.Controls.Add(this.dgvLeases, 0, 1);
            this.tlpLayout.Controls.Add(this.lblStatus, 0, 2);
            this.tlpLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLayout.Location = new System.Drawing.Point(0, 0);
            this.tlpLayout.Name = "tlpLayout";
            this.tlpLayout.RowCount = 3;
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.Size = new System.Drawing.Size(960, 520);
            this.tlpLayout.TabIndex = 0;
            // 
            // flpButtons
            // 
            this.flpButtons.AutoSize = true;
            this.flpButtons.Controls.Add(this.btnNew);
            this.flpButtons.Controls.Add(this.btnEdit);
            this.flpButtons.Controls.Add(this.btnRevoke);
            this.flpButtons.Controls.Add(this.btnRegen);
            this.flpButtons.Controls.Add(this.btnDelete);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.Location = new System.Drawing.Point(3, 3);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(954, 33);
            this.flpButtons.TabIndex = 0;
            this.flpButtons.WrapContents = true;
            // 
            // btnNew
            // 
            this.btnNew.AutoSize = true;
            this.btnNew.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnNew.Location = new System.Drawing.Point(3, 3);
            this.btnNew.Name = "btnNew";
            this.btnNew.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnNew.Size = new System.Drawing.Size(110, 27);
            this.btnNew.TabIndex = 0;
            this.btnNew.Text = "Neuer Zugang";
            this.btnNew.UseVisualStyleBackColor = true;
            this.btnNew.Click += new System.EventHandler(this.btnNew_Click);
            // 
            // btnEdit
            // 
            this.btnEdit.AutoSize = true;
            this.btnEdit.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnEdit.Enabled = false;
            this.btnEdit.Location = new System.Drawing.Point(119, 3);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnEdit.Size = new System.Drawing.Size(90, 27);
            this.btnEdit.TabIndex = 1;
            this.btnEdit.Text = "Bearbeiten";
            this.btnEdit.UseVisualStyleBackColor = true;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // btnRevoke
            // 
            this.btnRevoke.AutoSize = true;
            this.btnRevoke.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnRevoke.Enabled = false;
            this.btnRevoke.Location = new System.Drawing.Point(215, 3);
            this.btnRevoke.Name = "btnRevoke";
            this.btnRevoke.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnRevoke.Size = new System.Drawing.Size(165, 27);
            this.btnRevoke.TabIndex = 2;
            this.btnRevoke.Text = "Freischaltung entziehen";
            this.btnRevoke.UseVisualStyleBackColor = true;
            this.btnRevoke.Click += new System.EventHandler(this.btnRevoke_Click);
            // 
            // btnRegen
            // 
            this.btnRegen.AutoSize = true;
            this.btnRegen.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnRegen.Enabled = false;
            this.btnRegen.Location = new System.Drawing.Point(386, 3);
            this.btnRegen.Name = "btnRegen";
            this.btnRegen.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnRegen.Size = new System.Drawing.Size(130, 27);
            this.btnRegen.TabIndex = 3;
            this.btnRegen.Text = "Neu bereitstellen";
            this.btnRegen.UseVisualStyleBackColor = true;
            this.btnRegen.Click += new System.EventHandler(this.btnRegen_Click);
            // 
            // btnDelete
            // 
            this.btnDelete.AutoSize = true;
            this.btnDelete.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnDelete.Enabled = false;
            this.btnDelete.Location = new System.Drawing.Point(522, 3);
            this.btnDelete.Name = "btnDelete";
            this.btnDelete.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnDelete.Size = new System.Drawing.Size(75, 27);
            this.btnDelete.TabIndex = 4;
            this.btnDelete.Text = "Löschen";
            this.btnDelete.UseVisualStyleBackColor = true;
            this.btnDelete.Click += new System.EventHandler(this.btnDelete_Click);
            // 
            // dgvLeases
            // 
            this.dgvLeases.AllowUserToAddRows = false;
            this.dgvLeases.AllowUserToDeleteRows = false;
            this.dgvLeases.AllowUserToResizeRows = false;
            this.dgvLeases.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvLeases.BackgroundColor = System.Drawing.SystemColors.Window;
            this.dgvLeases.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvLeases.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvLeases.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colId,
            this.colName,
            this.colAktiv,
            this.colGates,
            this.colIp,
            this.colLastSeen,
            this.colKnocks,
            this.colIpChanges});
            this.dgvLeases.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvLeases.Location = new System.Drawing.Point(3, 42);
            this.dgvLeases.MultiSelect = false;
            this.dgvLeases.Name = "dgvLeases";
            this.dgvLeases.ReadOnly = true;
            this.dgvLeases.RowHeadersVisible = false;
            this.dgvLeases.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvLeases.Size = new System.Drawing.Size(954, 448);
            this.dgvLeases.TabIndex = 1;
            this.dgvLeases.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvLeases_CellDoubleClick);
            this.dgvLeases.SelectionChanged += new System.EventHandler(this.dgvLeases_SelectionChanged);
            // 
            // colId
            // 
            this.colId.FillWeight = 35F;
            this.colId.HeaderText = "Id";
            this.colId.MinimumWidth = 40;
            this.colId.Name = "Id";
            this.colId.ReadOnly = true;
            this.colId.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colName
            // 
            this.colName.FillWeight = 150F;
            this.colName.HeaderText = "Name";
            this.colName.MinimumWidth = 40;
            this.colName.Name = "Name";
            this.colName.ReadOnly = true;
            this.colName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colAktiv
            // 
            this.colAktiv.FillWeight = 45F;
            this.colAktiv.HeaderText = "Aktiv";
            this.colAktiv.MinimumWidth = 40;
            this.colAktiv.Name = "Aktiv";
            this.colAktiv.ReadOnly = true;
            this.colAktiv.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colGates
            // 
            this.colGates.FillWeight = 130F;
            this.colGates.HeaderText = "Gates";
            this.colGates.MinimumWidth = 40;
            this.colGates.Name = "Gates";
            this.colGates.ReadOnly = true;
            this.colGates.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colIp
            // 
            this.colIp.FillWeight = 170F;
            this.colIp.HeaderText = "Freigeschaltete IP";
            this.colIp.MinimumWidth = 40;
            this.colIp.Name = "Ip";
            this.colIp.ReadOnly = true;
            this.colIp.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLastSeen
            // 
            this.colLastSeen.FillWeight = 140F;
            this.colLastSeen.HeaderText = "Zuletzt gesehen";
            this.colLastSeen.MinimumWidth = 40;
            this.colLastSeen.Name = "LastSeen";
            this.colLastSeen.ReadOnly = true;
            this.colLastSeen.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colKnocks
            // 
            this.colKnocks.FillWeight = 80F;
            this.colKnocks.HeaderText = "Anzahl Klopfen";
            this.colKnocks.MinimumWidth = 40;
            this.colKnocks.Name = "Knocks";
            this.colKnocks.ReadOnly = true;
            this.colKnocks.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colIpChanges
            // 
            this.colIpChanges.FillWeight = 90F;
            this.colIpChanges.HeaderText = "Anzahl IP-Wechsel";
            this.colIpChanges.MinimumWidth = 40;
            this.colIpChanges.Name = "IpChanges";
            this.colIpChanges.ReadOnly = true;
            this.colIpChanges.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblStatus.Location = new System.Drawing.Point(6, 499);
            this.lblStatus.Margin = new System.Windows.Forms.Padding(6);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(0, 15);
            this.lblStatus.TabIndex = 2;
            // 
            // tmrRefresh
            // 
            this.tmrRefresh.Interval = 3000;
            this.tmrRefresh.Tick += new System.EventHandler(this.tmrRefresh_Tick);
            // 
            // LeasesTab
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.tlpLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Name = "LeasesTab";
            this.Size = new System.Drawing.Size(960, 520);
            this.tlpLayout.ResumeLayout(false);
            this.tlpLayout.PerformLayout();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLeases)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLayout;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnNew;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnRevoke;
        private System.Windows.Forms.Button btnRegen;
        private System.Windows.Forms.Button btnDelete;
        private System.Windows.Forms.DataGridView dgvLeases;
        private System.Windows.Forms.DataGridViewTextBoxColumn colId;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAktiv;
        private System.Windows.Forms.DataGridViewTextBoxColumn colGates;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIp;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLastSeen;
        private System.Windows.Forms.DataGridViewTextBoxColumn colKnocks;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIpChanges;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Timer tmrRefresh;
    }
}
