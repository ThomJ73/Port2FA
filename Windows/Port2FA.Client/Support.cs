using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using Port2FA.Core;

namespace Port2FA.Client
{
    /// <summary>Autostart ueber HKCU\...\Run (Wert Port2FAClient).</summary>
    internal static class StartupRegistry
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "Port2FAClient";

        public static string ExpectedCommand()
        {
            return "\"" + Application.ExecutablePath + "\" /tray";
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(ValueName);
                    return v != null && v.ToString().Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsCurrent()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(ValueName);
                    return v != null && string.Equals(v.ToString(), ExpectedCommand(), StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Setzt/loescht den Autostart-Eintrag. Wirft bei Fehlern.</summary>
        public static void SetEnabled(bool enabled)
        {
            if (enabled)
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) throw new InvalidOperationException(I18n.T("Registry key unavailable.", "Registrierungsschlüssel nicht verfügbar."));
                    k.SetValue(ValueName, ExpectedCommand(), RegistryValueKind.String);
                }
            }
            else
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k != null) k.DeleteValue(ValueName, false);
                }
            }
        }
    }

    /// <summary>Zur Laufzeit gezeichnete Symbole (keine Ressourcen noetig).</summary>
    internal static class AppIcons
    {
        public static Icon Create(Color fill)
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);
                    using (var b = new SolidBrush(fill))
                    {
                        g.FillEllipse(b, 1, 1, 29, 29);
                    }
                    using (var p = new Pen(Color.FromArgb(70, 0, 0, 0), 2.0f))
                    {
                        g.DrawEllipse(p, 1, 1, 29, 29);
                    }
                    using (var f = new Font("Segoe UI", 14.0f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString("2", f, Brushes.White, new RectangleF(0, 1, 32, 32), sf);
                    }
                }
                IntPtr h = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(h))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(h);
                }
            }
        }
    }
}
