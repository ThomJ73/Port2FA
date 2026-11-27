namespace Port2FA.Manager
{
    public partial class MainForm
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

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.tlpLayout = new System.Windows.Forms.TableLayoutPanel();
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tpLeases = new System.Windows.Forms.TabPage();
            this.ucLeasesTab = new Port2FA.Manager.LeasesTab();
            this.tpSettings = new System.Windows.Forms.TabPage();
            this.ucSettingsTab = new Port2FA.Manager.SettingsTab();
            this.tpStatus = new System.Windows.Forms.TabPage();
            this.ucStatusTab = new Port2FA.Manager.StatusTab();
            this.tlpFooter = new System.Windows.Forms.TableLayoutPanel();
            this.lblFooter = new System.Windows.Forms.Label();
            this.btnLanguage = new System.Windows.Forms.Button();
            this.btnDonate = new System.Windows.Forms.Button();
            this.tlpLayout.SuspendLayout();
            this.tabMain.SuspendLayout();
            this.tpLeases.SuspendLayout();
            this.tpSettings.SuspendLayout();
            this.tpStatus.SuspendLayout();
            this.tlpFooter.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpLayout
            // 
            this.tlpLayout.ColumnCount = 1;
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.Controls.Add(this.tabMain, 0, 0);
            this.tlpLayout.Controls.Add(this.tlpFooter, 0, 1);
            this.tlpLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLayout.Location = new System.Drawing.Point(0, 0);
            this.tlpLayout.Name = "tlpLayout";
            this.tlpLayout.RowCount = 2;
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.Size = new System.Drawing.Size(1000, 600);
            this.tlpLayout.TabIndex = 0;
            // 
            // tabMain
            // 
            this.tabMain.Controls.Add(this.tpLeases);
            this.tabMain.Controls.Add(this.tpSettings);
            this.tabMain.Controls.Add(this.tpStatus);
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Location = new System.Drawing.Point(3, 3);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(994, 560);
            this.tabMain.TabIndex = 0;
            // 
            // tpLeases
            // 
            this.tpLeases.Controls.Add(this.ucLeasesTab);
            this.tpLeases.Location = new System.Drawing.Point(4, 24);
            this.tpLeases.Name = "tpLeases";
            this.tpLeases.Padding = new System.Windows.Forms.Padding(4);
            this.tpLeases.Size = new System.Drawing.Size(986, 532);
            this.tpLeases.TabIndex = 0;
            this.tpLeases.Text = "Accesses";
            this.tpLeases.UseVisualStyleBackColor = true;
            // 
            // ucLeasesTab
            // 
            this.ucLeasesTab.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ucLeasesTab.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.ucLeasesTab.Location = new System.Drawing.Point(4, 4);
            this.ucLeasesTab.Name = "ucLeasesTab";
            this.ucLeasesTab.Size = new System.Drawing.Size(978, 524);
            this.ucLeasesTab.TabIndex = 0;
            // 
            // tpSettings
            // 
            this.tpSettings.Controls.Add(this.ucSettingsTab);
            this.tpSettings.Location = new System.Drawing.Point(4, 24);
            this.tpSettings.Name = "tpSettings";
            this.tpSettings.Padding = new System.Windows.Forms.Padding(4);
            this.tpSettings.Size = new System.Drawing.Size(986, 532);
            this.tpSettings.TabIndex = 1;
            this.tpSettings.Text = "Gates && Server";
            this.tpSettings.UseVisualStyleBackColor = true;
            // 
            // ucSettingsTab
            // 
            this.ucSettingsTab.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ucSettingsTab.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.ucSettingsTab.Location = new System.Drawing.Point(4, 4);
            this.ucSettingsTab.Name = "ucSettingsTab";
            this.ucSettingsTab.Size = new System.Drawing.Size(978, 524);
            this.ucSettingsTab.TabIndex = 0;
            // 
            // tpStatus
            // 
            this.tpStatus.Controls.Add(this.ucStatusTab);
            this.tpStatus.Location = new System.Drawing.Point(4, 24);
            this.tpStatus.Name = "tpStatus";
            this.tpStatus.Padding = new System.Windows.Forms.Padding(4);
            this.tpStatus.Size = new System.Drawing.Size(986, 532);
            this.tpStatus.TabIndex = 2;
            this.tpStatus.Text = "Status && Check";
            this.tpStatus.UseVisualStyleBackColor = true;
            // 
            // ucStatusTab
            // 
            this.ucStatusTab.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ucStatusTab.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.ucStatusTab.Location = new System.Drawing.Point(4, 4);
            this.ucStatusTab.Name = "ucStatusTab";
            this.ucStatusTab.Size = new System.Drawing.Size(978, 524);
            this.ucStatusTab.TabIndex = 0;
            // 
            // tlpFooter
            // 
            this.tlpFooter.AutoSize = true;
            this.tlpFooter.ColumnCount = 3;
            this.tlpFooter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFooter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpFooter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpFooter.Controls.Add(this.lblFooter, 0, 0);
            this.tlpFooter.Controls.Add(this.btnLanguage, 1, 0);
            this.tlpFooter.Controls.Add(this.btnDonate, 2, 0);
            this.tlpFooter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFooter.Location = new System.Drawing.Point(3, 566);
            this.tlpFooter.Name = "tlpFooter";
            this.tlpFooter.RowCount = 1;
            this.tlpFooter.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpFooter.Size = new System.Drawing.Size(994, 31);
            this.tlpFooter.TabIndex = 1;
            // 
            // lblFooter
            // 
            this.lblFooter.AutoSize = true;
            this.lblFooter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblFooter.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblFooter.Location = new System.Drawing.Point(3, 0);
            this.lblFooter.Name = "lblFooter";
            this.lblFooter.Padding = new System.Windows.Forms.Padding(4, 6, 4, 4);
            this.lblFooter.Size = new System.Drawing.Size(784, 31);
            this.lblFooter.TabIndex = 0;
            this.lblFooter.Text = "Configuration: –  –  The service applies changes automatically (~2 s), a restart is never needed.";
            // 
            // btnLanguage
            // 
            this.btnLanguage.AutoSize = true;
            this.btnLanguage.Location = new System.Drawing.Point(793, 3);
            this.btnLanguage.Name = "btnLanguage";
            this.btnLanguage.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.btnLanguage.Size = new System.Drawing.Size(110, 25);
            this.btnLanguage.TabIndex = 1;
            this.btnLanguage.Text = "Language: EN";
            this.btnLanguage.UseVisualStyleBackColor = true;
            this.btnLanguage.Click += new System.EventHandler(this.btnLanguage_Click);
            // 
            // btnDonate
            // 
            this.btnDonate.AutoSize = true;
            this.btnDonate.Location = new System.Drawing.Point(909, 3);
            this.btnDonate.Name = "btnDonate";
            this.btnDonate.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.btnDonate.Size = new System.Drawing.Size(82, 25);
            this.btnDonate.TabIndex = 2;
            this.btnDonate.Text = "Donate";
            this.btnDonate.UseVisualStyleBackColor = true;
            this.btnDonate.Click += new System.EventHandler(this.btnDonate_Click);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1000, 600);
            this.Controls.Add(this.tlpLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimumSize = new System.Drawing.Size(820, 480);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Port2FA Manager";
            this.tlpLayout.ResumeLayout(false);
            this.tlpLayout.PerformLayout();
            this.tabMain.ResumeLayout(false);
            this.tpLeases.ResumeLayout(false);
            this.tpSettings.ResumeLayout(false);
            this.tpStatus.ResumeLayout(false);
            this.tlpFooter.ResumeLayout(false);
            this.tlpFooter.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLayout;
        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tpLeases;
        private Port2FA.Manager.LeasesTab ucLeasesTab;
        private System.Windows.Forms.TabPage tpSettings;
        private Port2FA.Manager.SettingsTab ucSettingsTab;
        private System.Windows.Forms.TabPage tpStatus;
        private Port2FA.Manager.StatusTab ucStatusTab;
        private System.Windows.Forms.TableLayoutPanel tlpFooter;
        private System.Windows.Forms.Label lblFooter;
        private System.Windows.Forms.Button btnLanguage;
        private System.Windows.Forms.Button btnDonate;
    }
}
