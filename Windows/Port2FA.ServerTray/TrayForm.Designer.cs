namespace Port2FA.ServerTray
{
    partial class TrayForm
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
            this.components = new System.ComponentModel.Container();
            this.trayIcon = new System.Windows.Forms.NotifyIcon(this.components);
            this.trayMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.miService = new System.Windows.Forms.ToolStripMenuItem();
            this.miStartService = new System.Windows.Forms.ToolStripMenuItem();
            this.miStopService = new System.Windows.Forms.ToolStripMenuItem();
            this.miSettings = new System.Windows.Forms.ToolStripMenuItem();
            this.miSep = new System.Windows.Forms.ToolStripSeparator();
            this.miExit = new System.Windows.Forms.ToolStripMenuItem();
            this.tmrStatus = new System.Windows.Forms.Timer(this.components);
            this.trayMenu.SuspendLayout();
            this.SuspendLayout();
            // 
            // trayIcon
            // 
            this.trayIcon.ContextMenuStrip = this.trayMenu;
            this.trayIcon.Text = "Port2FA Server";
            // 
            // trayMenu
            // 
            this.trayMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miService,
            this.miSettings,
            this.miSep,
            this.miExit});
            this.trayMenu.Name = "trayMenu";
            this.trayMenu.Size = new System.Drawing.Size(170, 76);
            // 
            // miService
            // 
            this.miService.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miStartService,
            this.miStopService});
            this.miService.Name = "miService";
            this.miService.Size = new System.Drawing.Size(169, 22);
            this.miService.Text = "Port2FAService";
            // 
            // miStartService
            // 
            this.miStartService.Name = "miStartService";
            this.miStartService.Size = new System.Drawing.Size(160, 22);
            this.miStartService.Text = "Start service";
            // 
            // miStopService
            // 
            this.miStopService.Name = "miStopService";
            this.miStopService.Size = new System.Drawing.Size(160, 22);
            this.miStopService.Text = "Stop service";
            // 
            // miSettings
            // 
            this.miSettings.Name = "miSettings";
            this.miSettings.Size = new System.Drawing.Size(169, 22);
            this.miSettings.Text = "Settings";
            // 
            // miSep
            // 
            this.miSep.Name = "miSep";
            this.miSep.Size = new System.Drawing.Size(166, 6);
            // 
            // miExit
            // 
            this.miExit.Name = "miExit";
            this.miExit.Size = new System.Drawing.Size(169, 22);
            this.miExit.Text = "Exit";
            // 
            // tmrStatus
            // 
            this.tmrStatus.Interval = 5000;
            // 
            // TrayForm
            // 
            this.ClientSize = new System.Drawing.Size(200, 120);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.Name = "TrayForm";
            this.Opacity = 0D;
            this.ShowInTaskbar = false;
            this.Text = "Port2FA Server";
            this.WindowState = System.Windows.Forms.FormWindowState.Minimized;
            this.trayMenu.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private System.Windows.Forms.ToolStripMenuItem miService;
        private System.Windows.Forms.ToolStripMenuItem miStartService;
        private System.Windows.Forms.ToolStripMenuItem miStopService;
        private System.Windows.Forms.ToolStripMenuItem miSettings;
        private System.Windows.Forms.ToolStripSeparator miSep;
        private System.Windows.Forms.ToolStripMenuItem miExit;
        private System.Windows.Forms.Timer tmrStatus;
    }
}
