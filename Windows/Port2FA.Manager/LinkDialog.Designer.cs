namespace Port2FA.Manager
{
    public partial class LinkDialog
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
            this.lblWarning = new System.Windows.Forms.Label();
            this.lblHostWarning = new System.Windows.Forms.Label();
            this.txtLink = new System.Windows.Forms.TextBox();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCopy = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnClose = new System.Windows.Forms.Button();
            this.tlpLayout.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpLayout
            // 
            this.tlpLayout.ColumnCount = 1;
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.Controls.Add(this.lblWarning, 0, 0);
            this.tlpLayout.Controls.Add(this.lblHostWarning, 0, 1);
            this.tlpLayout.Controls.Add(this.txtLink, 0, 2);
            this.tlpLayout.Controls.Add(this.flpButtons, 0, 3);
            this.tlpLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLayout.Location = new System.Drawing.Point(0, 0);
            this.tlpLayout.Name = "tlpLayout";
            this.tlpLayout.Padding = new System.Windows.Forms.Padding(10);
            this.tlpLayout.RowCount = 4;
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.Size = new System.Drawing.Size(640, 430);
            this.tlpLayout.TabIndex = 0;
            // 
            // lblWarning
            // 
            this.lblWarning.AutoSize = true;
            this.lblWarning.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblWarning.ForeColor = System.Drawing.Color.Firebrick;
            this.lblWarning.Location = new System.Drawing.Point(13, 10);
            this.lblWarning.MaximumSize = new System.Drawing.Size(610, 0);
            this.lblWarning.Name = "lblWarning";
            this.lblWarning.Size = new System.Drawing.Size(605, 45);
            this.lblWarning.TabIndex = 0;
            this.lblWarning.Text = "ACHTUNG: Dieser Link enthält das Geheimnis des Zugangs im Klartext. Er wird nur EINMAL angezeigt und nirgends gespeichert. Geben Sie ihn ausschließlich über einen sicheren Kanal weiter (persönlich oder verschlüsselt).";
            // 
            // lblHostWarning
            // 
            this.lblHostWarning.AutoSize = true;
            this.lblHostWarning.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblHostWarning.ForeColor = System.Drawing.Color.DarkOrange;
            this.lblHostWarning.Location = new System.Drawing.Point(13, 55);
            this.lblHostWarning.MaximumSize = new System.Drawing.Size(610, 0);
            this.lblHostWarning.Name = "lblHostWarning";
            this.lblHostWarning.Size = new System.Drawing.Size(605, 45);
            this.lblHostWarning.TabIndex = 1;
            this.lblHostWarning.Text = "WARNUNG: \"PublicHost\" ist leer. Der Link enthält den Platzhalter \"SERVER\" statt eines Servernamens. Tragen Sie den Servernamen im Tab \"Gates & Server\" ein und stellen Sie den Zugang neu bereit (oder ersetzen Sie SERVER im Link von Hand).";
            this.lblHostWarning.UseMnemonic = false;
            // 
            // txtLink
            // 
            this.txtLink.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtLink.Font = new System.Drawing.Font("Consolas", 9F);
            this.txtLink.Location = new System.Drawing.Point(13, 103);
            this.txtLink.Multiline = true;
            this.txtLink.Name = "txtLink";
            this.txtLink.ReadOnly = true;
            this.txtLink.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLink.Size = new System.Drawing.Size(614, 275);
            this.txtLink.TabIndex = 2;
            // 
            // flpButtons
            // 
            this.flpButtons.AutoSize = true;
            this.flpButtons.Controls.Add(this.btnCopy);
            this.flpButtons.Controls.Add(this.btnSave);
            this.flpButtons.Controls.Add(this.btnClose);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.Location = new System.Drawing.Point(13, 384);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(614, 33);
            this.flpButtons.TabIndex = 3;
            // 
            // btnCopy
            // 
            this.btnCopy.AutoSize = true;
            this.btnCopy.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnCopy.Location = new System.Drawing.Point(3, 3);
            this.btnCopy.Name = "btnCopy";
            this.btnCopy.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnCopy.Size = new System.Drawing.Size(80, 27);
            this.btnCopy.TabIndex = 0;
            this.btnCopy.Text = "Kopieren";
            this.btnCopy.UseVisualStyleBackColor = true;
            this.btnCopy.Click += new System.EventHandler(this.btnCopy_Click);
            // 
            // btnSave
            // 
            this.btnSave.AutoSize = true;
            this.btnSave.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnSave.Location = new System.Drawing.Point(89, 3);
            this.btnSave.Name = "btnSave";
            this.btnSave.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnSave.Size = new System.Drawing.Size(190, 27);
            this.btnSave.TabIndex = 1;
            this.btnSave.Text = "Als Datei speichern (.p2fa)…";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // btnClose
            // 
            this.btnClose.AutoSize = true;
            this.btnClose.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnClose.Location = new System.Drawing.Point(285, 3);
            this.btnClose.Name = "btnClose";
            this.btnClose.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnClose.Size = new System.Drawing.Size(85, 27);
            this.btnClose.TabIndex = 2;
            this.btnClose.Text = "Schließen";
            this.btnClose.UseVisualStyleBackColor = true;
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            // 
            // LinkDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(640, 430);
            this.Controls.Add(this.tlpLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "LinkDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Bereitstellungs-Link";
            this.tlpLayout.ResumeLayout(false);
            this.tlpLayout.PerformLayout();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLayout;
        private System.Windows.Forms.Label lblWarning;
        private System.Windows.Forms.Label lblHostWarning;
        private System.Windows.Forms.TextBox txtLink;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnCopy;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnClose;
    }
}
