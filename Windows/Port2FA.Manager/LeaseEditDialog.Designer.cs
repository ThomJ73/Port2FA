namespace Port2FA.Manager
{
    public partial class LeaseEditDialog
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
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.chkEnabled = new System.Windows.Forms.CheckBox();
            this.chkAllGates = new System.Windows.Forms.CheckBox();
            this.lblHint = new System.Windows.Forms.Label();
            this.clbGates = new System.Windows.Forms.CheckedListBox();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnOk = new System.Windows.Forms.Button();
            this.tlpLayout.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpLayout
            // 
            this.tlpLayout.ColumnCount = 2;
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.Controls.Add(this.lblName, 0, 0);
            this.tlpLayout.Controls.Add(this.txtName, 1, 0);
            this.tlpLayout.Controls.Add(this.chkEnabled, 1, 1);
            this.tlpLayout.Controls.Add(this.chkAllGates, 0, 2);
            this.tlpLayout.Controls.Add(this.lblHint, 0, 3);
            this.tlpLayout.Controls.Add(this.clbGates, 0, 4);
            this.tlpLayout.Controls.Add(this.flpButtons, 0, 5);
            this.tlpLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLayout.Location = new System.Drawing.Point(0, 0);
            this.tlpLayout.Name = "tlpLayout";
            this.tlpLayout.Padding = new System.Windows.Forms.Padding(10);
            this.tlpLayout.RowCount = 6;
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLayout.Size = new System.Drawing.Size(420, 380);
            this.tlpLayout.TabIndex = 0;
            // 
            // lblName
            // 
            this.lblName.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(13, 16);
            this.lblName.Margin = new System.Windows.Forms.Padding(3, 6, 6, 6);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(42, 15);
            this.lblName.TabIndex = 0;
            this.lblName.Text = "Name:";
            // 
            // txtName
            // 
            this.txtName.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtName.Location = new System.Drawing.Point(64, 13);
            this.txtName.MaxLength = 64;
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(343, 23);
            this.txtName.TabIndex = 1;
            // 
            // chkEnabled
            // 
            this.chkEnabled.AutoSize = true;
            this.chkEnabled.Checked = true;
            this.chkEnabled.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkEnabled.Location = new System.Drawing.Point(64, 42);
            this.chkEnabled.Name = "chkEnabled";
            this.chkEnabled.Size = new System.Drawing.Size(53, 19);
            this.chkEnabled.TabIndex = 2;
            this.chkEnabled.Text = "Aktiv";
            this.chkEnabled.UseVisualStyleBackColor = true;
            // 
            // chkAllGates
            // 
            this.chkAllGates.AutoSize = true;
            this.tlpLayout.SetColumnSpan(this.chkAllGates, 2);
            this.chkAllGates.Location = new System.Drawing.Point(13, 67);
            this.chkAllGates.Name = "chkAllGates";
            this.chkAllGates.Size = new System.Drawing.Size(215, 19);
            this.chkAllGates.TabIndex = 3;
            this.chkAllGates.Text = "Alle Gates (auch später angelegte)";
            this.chkAllGates.UseVisualStyleBackColor = true;
            this.chkAllGates.CheckedChanged += new System.EventHandler(this.chkAllGates_CheckedChanged);
            // 
            // lblHint
            // 
            this.lblHint.AutoSize = true;
            this.tlpLayout.SetColumnSpan(this.lblHint, 2);
            this.lblHint.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblHint.Location = new System.Drawing.Point(13, 89);
            this.lblHint.MaximumSize = new System.Drawing.Size(390, 0);
            this.lblHint.Name = "lblHint";
            this.lblHint.Size = new System.Drawing.Size(210, 15);
            this.lblHint.TabIndex = 4;
            this.lblHint.Text = "Gates, die der Zugang öffnen darf:";
            this.lblHint.UseMnemonic = false;
            // 
            // clbGates
            // 
            this.clbGates.CheckOnClick = true;
            this.tlpLayout.SetColumnSpan(this.clbGates, 2);
            this.clbGates.Dock = System.Windows.Forms.DockStyle.Fill;
            this.clbGates.FormattingEnabled = true;
            this.clbGates.IntegralHeight = false;
            this.clbGates.Location = new System.Drawing.Point(13, 107);
            this.clbGates.Name = "clbGates";
            this.clbGates.Size = new System.Drawing.Size(394, 221);
            this.clbGates.TabIndex = 5;
            // 
            // flpButtons
            // 
            this.flpButtons.AutoSize = true;
            this.tlpLayout.SetColumnSpan(this.flpButtons, 2);
            this.flpButtons.Controls.Add(this.btnCancel);
            this.flpButtons.Controls.Add(this.btnOk);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Location = new System.Drawing.Point(13, 334);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(394, 33);
            this.flpButtons.TabIndex = 6;
            // 
            // btnCancel
            // 
            this.btnCancel.AutoSize = true;
            this.btnCancel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(306, 3);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnCancel.Size = new System.Drawing.Size(85, 27);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "Abbrechen";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // btnOk
            // 
            this.btnOk.AutoSize = true;
            this.btnOk.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnOk.Location = new System.Drawing.Point(250, 3);
            this.btnOk.Name = "btnOk";
            this.btnOk.Padding = new System.Windows.Forms.Padding(8, 2, 8, 2);
            this.btnOk.Size = new System.Drawing.Size(50, 27);
            this.btnOk.TabIndex = 0;
            this.btnOk.Text = "OK";
            this.btnOk.UseVisualStyleBackColor = true;
            this.btnOk.Click += new System.EventHandler(this.btnOk_Click);
            // 
            // LeaseEditDialog
            // 
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(420, 380);
            this.Controls.Add(this.tlpLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "LeaseEditDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Zugang bearbeiten";
            this.tlpLayout.ResumeLayout(false);
            this.tlpLayout.PerformLayout();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLayout;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.CheckBox chkEnabled;
        private System.Windows.Forms.CheckBox chkAllGates;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.CheckedListBox clbGates;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnOk;
    }
}
