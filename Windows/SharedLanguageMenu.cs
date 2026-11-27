using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Port2FA.Core;

namespace Port2FA.Ui
{
    /// <summary>
    /// Aufpoppende Sprachliste (EN, DE, FR, ES, IT) mit kleinen 18x12-Länderfahnen für btnLanguage.
    /// </summary>
    internal static class LanguageMenu
    {
        private static readonly Dictionary<string, Bitmap> Flags = new Dictionary<string, Bitmap>();

        public static Bitmap GetFlag(string code)
        {
            string key = I18n.Normalize(code);
            if (!Flags.TryGetValue(key, out var bmp))
            {
                bmp = DrawFlag(key);
                Flags[key] = bmp;
            }
            return bmp;
        }

        public static void ApplyButton(Button btn)
        {
            if (btn == null) return;
            btn.Image = GetFlag(I18n.CurrentLanguage);
            btn.ImageAlign = ContentAlignment.MiddleLeft;
            btn.TextImageRelation = TextImageRelation.ImageBeforeText;
            btn.Text = " " + I18n.ToggleButtonText;
        }

        public static void ShowPopup(Button anchor)
        {
            if (anchor == null || anchor.IsDisposed) return;
            var menu = new ContextMenuStrip { ShowImageMargin = true, ShowCheckMargin = false };
            foreach (var lang in I18n.SupportedLanguages)
            {
                string code = lang.Code;
                bool active = code == I18n.CurrentLanguage;
                var item = new ToolStripMenuItem(lang.NativeName, GetFlag(code))
                {
                    Checked = active
                };
                if (active)
                {
                    item.Font = new Font(menu.Font, FontStyle.Bold);
                }
                item.Click += (s, e) => I18n.SetLanguage(code, true);
                menu.Items.Add(item);
            }
            menu.Closed += (s, e) =>
            {
                if (!anchor.IsDisposed)
                {
                    anchor.BeginInvoke(new Action(() => menu.Dispose()));
                }
                else
                {
                    menu.Dispose();
                }
            };
            var pref = menu.GetPreferredSize(Size.Empty);
            // Über dem Button aufpoppen (da btnLanguage unten rechts im Fenster sitzt)
            menu.Show(anchor, new Point(0, -pref.Height));
        }

        private static Bitmap DrawFlag(string code)
        {
            const int w = 18;
            const int h = 12;
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                switch (code)
                {
                    case "de":
                        g.FillRectangle(new SolidBrush(Color.FromArgb(25, 25, 25)), 0, 0, w, 4);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(221, 0, 0)), 0, 4, w, 4);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(255, 206, 0)), 0, 8, w, 4);
                        break;
                    case "fr":
                        g.FillRectangle(new SolidBrush(Color.FromArgb(0, 85, 164)), 0, 0, 6, h);
                        g.FillRectangle(Brushes.White, 6, 0, 6, h);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(239, 65, 53)), 12, 0, 6, h);
                        break;
                    case "es":
                        g.FillRectangle(new SolidBrush(Color.FromArgb(170, 21, 27)), 0, 0, w, 3);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(241, 191, 0)), 0, 3, w, 6);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(170, 21, 27)), 0, 9, w, 3);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(170, 21, 27)), 4, 4, 2, 4);
                        break;
                    case "it":
                        g.FillRectangle(new SolidBrush(Color.FromArgb(0, 146, 70)), 0, 0, 6, h);
                        g.FillRectangle(Brushes.White, 6, 0, 6, h);
                        g.FillRectangle(new SolidBrush(Color.FromArgb(206, 43, 55)), 12, 0, 6, h);
                        break;
                    default: // "en" (Union Jack)
                        g.FillRectangle(new SolidBrush(Color.FromArgb(1, 33, 105)), 0, 0, w, h);
                        using (var pW = new Pen(Color.White, 2.4f))
                        using (var pR = new Pen(Color.FromArgb(200, 16, 46), 1.1f))
                        {
                            g.DrawLine(pW, 0, 0, w, h);
                            g.DrawLine(pW, w, 0, 0, h);
                            g.DrawLine(pR, 0, 0, w, h);
                            g.DrawLine(pR, w, 0, 0, h);
                        }
                        g.FillRectangle(Brushes.White, 7, 0, 4, h);
                        g.FillRectangle(Brushes.White, 0, 4, w, 4);
                        using (var rBrush = new SolidBrush(Color.FromArgb(200, 16, 46)))
                        {
                            g.FillRectangle(rBrush, 8, 0, 2, h);
                            g.FillRectangle(rBrush, 0, 5, w, 2);
                        }
                        break;
                }
                g.SmoothingMode = SmoothingMode.None;
                using (var border = new Pen(Color.FromArgb(150, 150, 150), 1f))
                {
                    g.DrawRectangle(border, 0, 0, w - 1, h - 1);
                }
            }
            return bmp;
        }
    }
}
