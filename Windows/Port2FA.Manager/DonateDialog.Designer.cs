namespace Port2FA.Manager
{
    partial class DonateDialog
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

        private void InitializeComponent()
        {
            this.tlpMain = new System.Windows.Forms.TableLayoutPanel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblIntro = new System.Windows.Forms.Label();
            this.tlpLinks = new System.Windows.Forms.TableLayoutPanel();
            this.lblPayPal = new System.Windows.Forms.Label();
            this.lnkPayPal = new System.Windows.Forms.LinkLabel();
            this.lblGitHub = new System.Windows.Forms.Label();
            this.lnkGitHub = new System.Windows.Forms.LinkLabel();
            this.lblNote = new System.Windows.Forms.Label();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOk = new System.Windows.Forms.Button();
            this.tlpMain.SuspendLayout();
            this.tlpLinks.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpMain
            //
            this.tlpMain.ColumnCount = 1;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Controls.Add(this.lblTitle, 0, 0);
            this.tlpMain.Controls.Add(this.lblIntro, 0, 1);
            this.tlpMain.Controls.Add(this.tlpLinks, 0, 2);
            this.tlpMain.Controls.Add(this.lblNote, 0, 3);
            this.tlpMain.Controls.Add(this.flpButtons, 0, 4);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Location = new System.Drawing.Point(0, 0);
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.Padding = new System.Windows.Forms.Padding(16);
            this.tlpMain.RowCount = 5;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.Size = new System.Drawing.Size(470, 240);
            this.tlpMain.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Location = new System.Drawing.Point(19, 16);
            this.lblTitle.Margin = new System.Windows.Forms.Padding(3, 0, 3, 8);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(272, 19);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Support Port2FA (Pay-what-you-want)";
            //
            // lblIntro
            //
            this.lblIntro.AutoSize = true;
            this.lblIntro.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblIntro.Location = new System.Drawing.Point(19, 43);
            this.lblIntro.Margin = new System.Windows.Forms.Padding(3, 0, 3, 10);
            this.lblIntro.MaximumSize = new System.Drawing.Size(430, 0);
            this.lblIntro.Name = "lblIntro";
            this.lblIntro.Size = new System.Drawing.Size(432, 30);
            this.lblIntro.TabIndex = 1;
            this.lblIntro.Text = "If this app helps make your server more secure and you value that, feel free to support my work at:";
            //
            // tlpLinks
            //
            this.tlpLinks.AutoSize = true;
            this.tlpLinks.ColumnCount = 2;
            this.tlpLinks.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLinks.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLinks.Controls.Add(this.lblPayPal, 0, 0);
            this.tlpLinks.Controls.Add(this.lnkPayPal, 1, 0);
            this.tlpLinks.Controls.Add(this.lblGitHub, 0, 1);
            this.tlpLinks.Controls.Add(this.lnkGitHub, 1, 1);
            this.tlpLinks.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlpLinks.Location = new System.Drawing.Point(19, 86);
            this.tlpLinks.Name = "tlpLinks";
            this.tlpLinks.RowCount = 2;
            this.tlpLinks.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLinks.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpLinks.Size = new System.Drawing.Size(432, 54);
            this.tlpLinks.TabIndex = 2;
            //
            // lblPayPal
            //
            this.lblPayPal.AutoSize = true;
            this.lblPayPal.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblPayPal.Location = new System.Drawing.Point(3, 4);
            this.lblPayPal.Margin = new System.Windows.Forms.Padding(3, 4, 12, 6);
            this.lblPayPal.Name = "lblPayPal";
            this.lblPayPal.Size = new System.Drawing.Size(50, 15);
            this.lblPayPal.TabIndex = 0;
            this.lblPayPal.Text = "PayPal:";
            //
            // lnkPayPal
            //
            this.lnkPayPal.AutoSize = true;
            this.lnkPayPal.Location = new System.Drawing.Point(116, 4);
            this.lnkPayPal.Margin = new System.Windows.Forms.Padding(3, 4, 3, 6);
            this.lnkPayPal.Name = "lnkPayPal";
            this.lnkPayPal.Size = new System.Drawing.Size(160, 15);
            this.lnkPayPal.TabIndex = 1;
            this.lnkPayPal.TabStop = true;
            this.lnkPayPal.Text = "https://paypal.me/thomj73";
            this.lnkPayPal.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkPayPal_LinkClicked);
            //
            // lblGitHub
            //
            this.lblGitHub.AutoSize = true;
            this.lblGitHub.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblGitHub.Location = new System.Drawing.Point(3, 29);
            this.lblGitHub.Margin = new System.Windows.Forms.Padding(3, 4, 12, 6);
            this.lblGitHub.Name = "lblGitHub";
            this.lblGitHub.Size = new System.Drawing.Size(101, 15);
            this.lblGitHub.TabIndex = 2;
            this.lblGitHub.Text = "GitHub Sponsors:";
            //
            // lnkGitHub
            //
            this.lnkGitHub.AutoSize = true;
            this.lnkGitHub.Location = new System.Drawing.Point(116, 29);
            this.lnkGitHub.Margin = new System.Windows.Forms.Padding(3, 4, 3, 6);
            this.lnkGitHub.Name = "lnkGitHub";
            this.lnkGitHub.Size = new System.Drawing.Size(218, 15);
            this.lnkGitHub.TabIndex = 3;
            this.lnkGitHub.TabStop = true;
            this.lnkGitHub.Text = "https://github.com/sponsors/ThomJ73";
            this.lnkGitHub.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkGitHub_LinkClicked);
            //
            // lblNote
            //
            this.lblNote.AutoSize = true;
            this.lblNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblNote.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblNote.Location = new System.Drawing.Point(19, 151);
            this.lblNote.Margin = new System.Windows.Forms.Padding(3, 8, 3, 8);
            this.lblNote.MaximumSize = new System.Drawing.Size(430, 0);
            this.lblNote.Name = "lblNote";
            this.lblNote.Size = new System.Drawing.Size(432, 24);
            this.lblNote.TabIndex = 3;
            this.lblNote.Text = "(For example, around $100 per secured server) — appreciate it!";
            //
            // flpButtons
            //
            this.flpButtons.AutoSize = true;
            this.flpButtons.Controls.Add(this.btnOk);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Location = new System.Drawing.Point(19, 186);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(432, 34);
            this.flpButtons.TabIndex = 4;
            //
            // btnOk
            //
            this.btnOk.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnOk.Location = new System.Drawing.Point(339, 3);
            this.btnOk.Name = "btnOk";
            this.btnOk.Size = new System.Drawing.Size(90, 28);
            this.btnOk.TabIndex = 0;
            this.btnOk.Text = "OK";
            this.btnOk.UseVisualStyleBackColor = true;
            //
            // DonateDialog
            //
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnOk;
            this.ClientSize = new System.Drawing.Size(470, 240);
            this.Controls.Add(this.tlpMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "DonateDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Support Port2FA";
            this.tlpMain.ResumeLayout(false);
            this.tlpMain.PerformLayout();
            this.tlpLinks.ResumeLayout(false);
            this.tlpLinks.PerformLayout();
            this.flpButtons.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblIntro;
        private System.Windows.Forms.TableLayoutPanel tlpLinks;
        private System.Windows.Forms.Label lblPayPal;
        private System.Windows.Forms.LinkLabel lnkPayPal;
        private System.Windows.Forms.Label lblGitHub;
        private System.Windows.Forms.LinkLabel lnkGitHub;
        private System.Windows.Forms.Label lblNote;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnOk;
    }
}
