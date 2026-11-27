namespace Port2FA.Manager
{
    public partial class StatusTab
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
            this.grpService = new System.Windows.Forms.GroupBox();
            this.flpServiceRow = new System.Windows.Forms.FlowLayoutPanel();
            this.lblServiceCaption = new System.Windows.Forms.Label();
            this.lblServiceStatus = new System.Windows.Forms.Label();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnStop = new System.Windows.Forms.Button();
            this.grpRules = new System.Windows.Forms.GroupBox();
            this.tlpRules = new System.Windows.Forms.TableLayoutPanel();
            this.flpRulesTop = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRules = new System.Windows.Forms.Button();
            this.lblRulesInfo = new System.Windows.Forms.Label();
            this.lstRules = new System.Windows.Forms.ListBox();
            this.grpCheck = new System.Windows.Forms.GroupBox();
            this.tlpCheck = new System.Windows.Forms.TableLayoutPanel();
            this.btnCheck = new System.Windows.Forms.Button();
            this.txtResult = new System.Windows.Forms.TextBox();
            this.tmrService = new System.Windows.Forms.Timer(this.components);
            this.tlpLayout.SuspendLayout();
            this.grpService.SuspendLayout();
            this.flpServiceRow.SuspendLayout();
            this.grpRules.SuspendLayout();
            this.tlpRules.SuspendLayout();
            this.flpRulesTop.SuspendLayout();
            this.grpCheck.SuspendLayout();
            this.tlpCheck.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpLayout
            // 
            this.tlpLayout.ColumnCount = 1;
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.Controls.Add(this.grpService, 0, 0);
            this.tlpLayout.Controls.Add(this.grpRules, 0, 1);
            this.tlpLayout.Controls.Add(this.grpCheck, 0, 2);
            this.tlpLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLayout.Location = new System.Drawing.Point(0, 0);
            this.tlpLayout.Name = "tlpLayout";
            this.tlpLayout.RowCount = 3;
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this.tlpLayout.Size = new System.Drawing.Size(960, 520);
            this.tlpLayout.TabIndex = 0;
            // 
            // grpService
            // 
            this.grpService.AutoSize = true;
            this.grpService.Controls.Add(this.flpServiceRow);
            this.grpService.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpService.Location = new System.Drawing.Point(3, 3);
            this.grpService.Name = "grpService";
            this.grpService.Padding = new System.Windows.Forms.Padding(8);
            this.grpService.Size = new System.Drawing.Size(954, 65);
            this.grpService.TabIndex = 0;
            this.grpService.TabStop = false;
            this.grpService.Text = "Service";
            // 
            // flpServiceRow
            // 
            this.flpServiceRow.AutoSize = true;
            this.flpServiceRow.Controls.Add(this.lblServiceCaption);
            this.flpServiceRow.Controls.Add(this.lblServiceStatus);
            this.flpServiceRow.Controls.Add(this.btnStart);
            this.flpServiceRow.Controls.Add(this.btnStop);
            this.flpServiceRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpServiceRow.Location = new System.Drawing.Point(8, 24);
            this.flpServiceRow.Name = "flpServiceRow";
            this.flpServiceRow.Size = new System.Drawing.Size(938, 33);
            this.flpServiceRow.TabIndex = 0;
            // 
            // lblServiceCaption
            // 
            this.lblServiceCaption.AutoSize = true;
            this.lblServiceCaption.Location = new System.Drawing.Point(3, 7);
            this.lblServiceCaption.Margin = new System.Windows.Forms.Padding(3, 7, 3, 3);
            this.lblServiceCaption.Name = "lblServiceCaption";
            this.lblServiceCaption.Size = new System.Drawing.Size(145, 15);
            this.lblServiceCaption.TabIndex = 0;
            this.lblServiceCaption.Text = "Service \"Port2FAService\":";
            this.lblServiceCaption.UseMnemonic = false;
            // 
            // lblServiceStatus
            // 
            this.lblServiceStatus.AutoSize = true;
            this.lblServiceStatus.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblServiceStatus.Location = new System.Drawing.Point(154, 7);
            this.lblServiceStatus.Margin = new System.Windows.Forms.Padding(3, 7, 12, 3);
            this.lblServiceStatus.Name = "lblServiceStatus";
            this.lblServiceStatus.Size = new System.Drawing.Size(102, 15);
            this.lblServiceStatus.TabIndex = 1;
            this.lblServiceStatus.Text = "checking …";
            this.lblServiceStatus.UseMnemonic = false;
            // 
            // btnStart
            // 
            this.btnStart.AutoSize = true;
            this.btnStart.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnStart.Enabled = false;
            this.btnStart.Location = new System.Drawing.Point(271, 3);
            this.btnStart.Name = "btnStart";
            this.btnStart.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnStart.Size = new System.Drawing.Size(68, 27);
            this.btnStart.TabIndex = 2;
            this.btnStart.Text = "Start";
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // btnStop
            // 
            this.btnStop.AutoSize = true;
            this.btnStop.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnStop.Enabled = false;
            this.btnStop.Location = new System.Drawing.Point(345, 3);
            this.btnStop.Name = "btnStop";
            this.btnStop.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnStop.Size = new System.Drawing.Size(75, 27);
            this.btnStop.TabIndex = 3;
            this.btnStop.Text = "Stop";
            this.btnStop.UseVisualStyleBackColor = true;
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);
            // 
            // grpRules
            // 
            this.grpRules.Controls.Add(this.tlpRules);
            this.grpRules.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpRules.Location = new System.Drawing.Point(3, 74);
            this.grpRules.Name = "grpRules";
            this.grpRules.Padding = new System.Windows.Forms.Padding(8);
            this.grpRules.Size = new System.Drawing.Size(954, 173);
            this.grpRules.TabIndex = 1;
            this.grpRules.TabStop = false;
            this.grpRules.Text = "Existing Firewall Rules (Prefix \"!Port2FA_\")";
            // 
            // tlpRules
            // 
            this.tlpRules.ColumnCount = 1;
            this.tlpRules.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRules.Controls.Add(this.flpRulesTop, 0, 0);
            this.tlpRules.Controls.Add(this.lstRules, 0, 1);
            this.tlpRules.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRules.Location = new System.Drawing.Point(8, 24);
            this.tlpRules.Name = "tlpRules";
            this.tlpRules.RowCount = 2;
            this.tlpRules.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpRules.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRules.Size = new System.Drawing.Size(938, 141);
            this.tlpRules.TabIndex = 0;
            // 
            // flpRulesTop
            // 
            this.flpRulesTop.AutoSize = true;
            this.flpRulesTop.Controls.Add(this.btnRules);
            this.flpRulesTop.Controls.Add(this.lblRulesInfo);
            this.flpRulesTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpRulesTop.Location = new System.Drawing.Point(3, 3);
            this.flpRulesTop.Name = "flpRulesTop";
            this.flpRulesTop.Size = new System.Drawing.Size(932, 33);
            this.flpRulesTop.TabIndex = 0;
            // 
            // btnRules
            // 
            this.btnRules.AutoSize = true;
            this.btnRules.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnRules.Location = new System.Drawing.Point(3, 3);
            this.btnRules.Name = "btnRules";
            this.btnRules.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnRules.Size = new System.Drawing.Size(145, 27);
            this.btnRules.TabIndex = 0;
            this.btnRules.Text = "Refresh Rules";
            this.btnRules.UseVisualStyleBackColor = true;
            this.btnRules.Click += new System.EventHandler(this.btnRules_Click);
            // 
            // lblRulesInfo
            // 
            this.lblRulesInfo.AutoSize = true;
            this.lblRulesInfo.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblRulesInfo.Location = new System.Drawing.Point(157, 7);
            this.lblRulesInfo.Margin = new System.Windows.Forms.Padding(6, 7, 3, 3);
            this.lblRulesInfo.Name = "lblRulesInfo";
            this.lblRulesInfo.Size = new System.Drawing.Size(0, 15);
            this.lblRulesInfo.TabIndex = 1;
            // 
            // lstRules
            // 
            this.lstRules.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstRules.FormattingEnabled = true;
            this.lstRules.IntegralHeight = false;
            this.lstRules.ItemHeight = 15;
            this.lstRules.Location = new System.Drawing.Point(3, 42);
            this.lstRules.Name = "lstRules";
            this.lstRules.Size = new System.Drawing.Size(932, 96);
            this.lstRules.TabIndex = 1;
            this.lstRules.SelectedIndexChanged += new System.EventHandler(this.lstRules_SelectedIndexChanged);
            this.lstRules.MouseClick += new System.Windows.Forms.MouseEventHandler(this.lstRules_MouseClick);
            // 
            // grpCheck
            // 
            this.grpCheck.Controls.Add(this.tlpCheck);
            this.grpCheck.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpCheck.Location = new System.Drawing.Point(3, 253);
            this.grpCheck.Name = "grpCheck";
            this.grpCheck.Padding = new System.Windows.Forms.Padding(8);
            this.grpCheck.Size = new System.Drawing.Size(954, 264);
            this.grpCheck.TabIndex = 2;
            this.grpCheck.TabStop = false;
            this.grpCheck.Text = "Check";
            // 
            // tlpCheck
            // 
            this.tlpCheck.ColumnCount = 1;
            this.tlpCheck.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpCheck.Controls.Add(this.btnCheck, 0, 0);
            this.tlpCheck.Controls.Add(this.txtResult, 0, 1);
            this.tlpCheck.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpCheck.Location = new System.Drawing.Point(8, 24);
            this.tlpCheck.Name = "tlpCheck";
            this.tlpCheck.RowCount = 2;
            this.tlpCheck.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCheck.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpCheck.Size = new System.Drawing.Size(938, 232);
            this.tlpCheck.TabIndex = 0;
            // 
            // btnCheck
            // 
            this.btnCheck.AutoSize = true;
            this.btnCheck.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnCheck.Location = new System.Drawing.Point(3, 3);
            this.btnCheck.Name = "btnCheck";
            this.btnCheck.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnCheck.Size = new System.Drawing.Size(115, 27);
            this.btnCheck.TabIndex = 0;
            this.btnCheck.Text = "Check Firewall";
            this.btnCheck.UseVisualStyleBackColor = true;
            this.btnCheck.Click += new System.EventHandler(this.btnCheck_Click);
            // 
            // txtResult
            // 
            this.txtResult.BackColor = System.Drawing.SystemColors.Window;
            this.txtResult.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtResult.Location = new System.Drawing.Point(3, 36);
            this.txtResult.Multiline = true;
            this.txtResult.Name = "txtResult";
            this.txtResult.ReadOnly = true;
            this.txtResult.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtResult.Size = new System.Drawing.Size(932, 193);
            this.txtResult.TabIndex = 1;
            // 
            // tmrService
            // 
            this.tmrService.Interval = 5000;
            this.tmrService.Tick += new System.EventHandler(this.tmrService_Tick);
            // 
            // StatusTab
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.tlpLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Name = "StatusTab";
            this.Size = new System.Drawing.Size(960, 520);
            this.tlpLayout.ResumeLayout(false);
            this.tlpLayout.PerformLayout();
            this.grpService.ResumeLayout(false);
            this.grpService.PerformLayout();
            this.flpServiceRow.ResumeLayout(false);
            this.flpServiceRow.PerformLayout();
            this.grpRules.ResumeLayout(false);
            this.tlpRules.ResumeLayout(false);
            this.tlpRules.PerformLayout();
            this.flpRulesTop.ResumeLayout(false);
            this.flpRulesTop.PerformLayout();
            this.grpCheck.ResumeLayout(false);
            this.tlpCheck.ResumeLayout(false);
            this.tlpCheck.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLayout;
        private System.Windows.Forms.GroupBox grpService;
        private System.Windows.Forms.FlowLayoutPanel flpServiceRow;
        private System.Windows.Forms.Label lblServiceCaption;
        private System.Windows.Forms.Label lblServiceStatus;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.GroupBox grpRules;
        private System.Windows.Forms.TableLayoutPanel tlpRules;
        private System.Windows.Forms.FlowLayoutPanel flpRulesTop;
        private System.Windows.Forms.Button btnRules;
        private System.Windows.Forms.Label lblRulesInfo;
        private System.Windows.Forms.ListBox lstRules;
        private System.Windows.Forms.GroupBox grpCheck;
        private System.Windows.Forms.TableLayoutPanel tlpCheck;
        private System.Windows.Forms.Button btnCheck;
        private System.Windows.Forms.TextBox txtResult;
        private System.Windows.Forms.Timer tmrService;
    }
}
