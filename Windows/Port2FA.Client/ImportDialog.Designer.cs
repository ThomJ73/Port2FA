namespace Port2FA.Client
{
    partial class ImportDialog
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
            this.tlMain = new System.Windows.Forms.TableLayoutPanel();
            this.lblLinkPrompt = new System.Windows.Forms.Label();
            this.tlLinkRow = new System.Windows.Forms.TableLayoutPanel();
            this.txtLink = new System.Windows.Forms.TextBox();
            this.btnPaste = new System.Windows.Forms.Button();
            this.btnFile = new System.Windows.Forms.Button();
            this.lblInfo = new System.Windows.Forms.Label();
            this.lblNamePrompt = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnOk = new System.Windows.Forms.Button();
            this.tlMain.SuspendLayout();
            this.tlLinkRow.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlMain
            // 
            this.tlMain.ColumnCount = 1;
            this.tlMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlMain.Controls.Add(this.lblLinkPrompt, 0, 0);
            this.tlMain.Controls.Add(this.tlLinkRow, 0, 1);
            this.tlMain.Controls.Add(this.lblInfo, 0, 2);
            this.tlMain.Controls.Add(this.lblNamePrompt, 0, 3);
            this.tlMain.Controls.Add(this.txtName, 0, 4);
            this.tlMain.Controls.Add(this.flpButtons, 0, 5);
            this.tlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlMain.Location = new System.Drawing.Point(0, 0);
            this.tlMain.Name = "tlMain";
            this.tlMain.Padding = new System.Windows.Forms.Padding(12);
            this.tlMain.RowCount = 6;
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlMain.Size = new System.Drawing.Size(560, 250);
            this.tlMain.TabIndex = 0;
            // 
            // lblLinkPrompt
            // 
            this.lblLinkPrompt.AutoSize = true;
            this.lblLinkPrompt.Location = new System.Drawing.Point(12, 12);
            this.lblLinkPrompt.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.lblLinkPrompt.Name = "lblLinkPrompt";
            this.lblLinkPrompt.Size = new System.Drawing.Size(296, 15);
            this.lblLinkPrompt.TabIndex = 0;
            this.lblLinkPrompt.Text = "Zugangs-Link (p2fa2://…) einfügen oder Datei wählen:";
            // 
            // tlLinkRow
            // 
            this.tlLinkRow.AutoSize = true;
            this.tlLinkRow.ColumnCount = 3;
            this.tlLinkRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlLinkRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlLinkRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlLinkRow.Controls.Add(this.txtLink, 0, 0);
            this.tlLinkRow.Controls.Add(this.btnPaste, 1, 0);
            this.tlLinkRow.Controls.Add(this.btnFile, 2, 0);
            this.tlLinkRow.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlLinkRow.Location = new System.Drawing.Point(12, 31);
            this.tlLinkRow.Margin = new System.Windows.Forms.Padding(0);
            this.tlLinkRow.Name = "tlLinkRow";
            this.tlLinkRow.RowCount = 1;
            this.tlLinkRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlLinkRow.Size = new System.Drawing.Size(536, 31);
            this.tlLinkRow.TabIndex = 1;
            // 
            // txtLink
            // 
            this.txtLink.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtLink.Location = new System.Drawing.Point(3, 3);
            this.txtLink.MaxLength = 2000;
            this.txtLink.Name = "txtLink";
            this.txtLink.Size = new System.Drawing.Size(392, 23);
            this.txtLink.TabIndex = 0;
            this.txtLink.UseSystemPasswordChar = true;
            // 
            // btnPaste
            // 
            this.btnPaste.AutoSize = true;
            this.btnPaste.Location = new System.Drawing.Point(401, 3);
            this.btnPaste.Name = "btnPaste";
            this.btnPaste.Size = new System.Drawing.Size(66, 25);
            this.btnPaste.TabIndex = 1;
            this.btnPaste.Text = "Einfügen";
            this.btnPaste.UseVisualStyleBackColor = true;
            // 
            // btnFile
            // 
            this.btnFile.AutoSize = true;
            this.btnFile.Location = new System.Drawing.Point(473, 3);
            this.btnFile.Name = "btnFile";
            this.btnFile.Size = new System.Drawing.Size(60, 25);
            this.btnFile.TabIndex = 2;
            this.btnFile.Text = "Datei…";
            this.btnFile.UseVisualStyleBackColor = true;
            // 
            // lblInfo
            // 
            this.lblInfo.AutoSize = true;
            this.lblInfo.ForeColor = System.Drawing.Color.DimGray;
            this.lblInfo.Location = new System.Drawing.Point(12, 70);
            this.lblInfo.Margin = new System.Windows.Forms.Padding(0, 8, 0, 8);
            this.lblInfo.MaximumSize = new System.Drawing.Size(520, 0);
            this.lblInfo.Name = "lblInfo";
            this.lblInfo.Size = new System.Drawing.Size(316, 15);
            this.lblInfo.TabIndex = 2;
            this.lblInfo.Text = "Der Link wird aus Sicherheitsgründen verdeckt angezeigt.";
            // 
            // lblNamePrompt
            // 
            this.lblNamePrompt.AutoSize = true;
            this.lblNamePrompt.Location = new System.Drawing.Point(12, 93);
            this.lblNamePrompt.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.lblNamePrompt.Name = "lblNamePrompt";
            this.lblNamePrompt.Size = new System.Drawing.Size(84, 15);
            this.lblNamePrompt.TabIndex = 3;
            this.lblNamePrompt.Text = "Anzeigename:";
            // 
            // txtName
            // 
            this.txtName.Dock = System.Windows.Forms.DockStyle.Top;
            this.txtName.Location = new System.Drawing.Point(15, 115);
            this.txtName.MaxLength = 60;
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(530, 23);
            this.txtName.TabIndex = 4;
            // 
            // flpButtons
            // 
            this.flpButtons.Controls.Add(this.btnCancel);
            this.flpButtons.Controls.Add(this.btnOk);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Location = new System.Drawing.Point(15, 144);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(530, 91);
            this.flpButtons.TabIndex = 5;
            // 
            // btnCancel
            // 
            this.btnCancel.AutoSize = true;
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(449, 3);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(78, 25);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "Abbrechen";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // btnOk
            // 
            this.btnOk.AutoSize = true;
            this.btnOk.Enabled = false;
            this.btnOk.Location = new System.Drawing.Point(359, 3);
            this.btnOk.Name = "btnOk";
            this.btnOk.Size = new System.Drawing.Size(84, 25);
            this.btnOk.TabIndex = 0;
            this.btnOk.Text = "Importieren";
            this.btnOk.UseVisualStyleBackColor = true;
            // 
            // ImportDialog
            // 
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(560, 250);
            this.Controls.Add(this.tlMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ImportDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Zugang importieren";
            this.tlMain.ResumeLayout(false);
            this.tlMain.PerformLayout();
            this.tlLinkRow.ResumeLayout(false);
            this.tlLinkRow.PerformLayout();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlMain;
        private System.Windows.Forms.Label lblLinkPrompt;
        private System.Windows.Forms.TableLayoutPanel tlLinkRow;
        private System.Windows.Forms.TextBox txtLink;
        private System.Windows.Forms.Button btnPaste;
        private System.Windows.Forms.Button btnFile;
        private System.Windows.Forms.Label lblInfo;
        private System.Windows.Forms.Label lblNamePrompt;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnOk;
    }
}
