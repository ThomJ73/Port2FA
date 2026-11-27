using System;
using Microsoft.Win32;

namespace Port2FA.Core
{
    public sealed class LanguageInfo
    {
        public string Code { get; }
        public string NativeName { get; }

        public LanguageInfo(string code, string nativeName)
        {
            Code = code;
            NativeName = nativeName;
        }
    }

    /// <summary>
    /// Mehrsprachigkeit (Standard: Englisch "en"; umschaltbar auf de, fr, es, it).
    /// Liest zuerst HKCU\Software\Port2FA\Language, dann HKLM\Software\Port2FA\Language (vom Setup),
    /// sonst Standard "en".
    /// </summary>
    public static class I18n
    {
        private const string RegSubKey = @"Software\Port2FA";
        private const string RegValueName = "Language";

        public static readonly LanguageInfo[] SupportedLanguages =
        {
            new LanguageInfo("en", "English"),
            new LanguageInfo("de", "Deutsch"),
            new LanguageInfo("fr", "Français"),
            new LanguageInfo("es", "Español"),
            new LanguageInfo("it", "Italiano")
        };

        private static string _lang = "en";

        public static string CurrentLanguage => _lang;
        public static bool IsGerman => _lang == "de";

        public static event EventHandler LanguageChanged;

        public static string T(string en, string de)
        {
            if (_lang == "en") return en;
            if (_lang == "de") return de;
            return I18nTranslations.Lookup(_lang, en) ?? en;
        }

        public static string CurrentNativeName
        {
            get
            {
                foreach (var l in SupportedLanguages)
                    if (l.Code == _lang) return l.NativeName;
                return "English";
            }
        }

        public static string ToggleButtonText => CurrentNativeName + " ▾";

        public static string Normalize(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return "en";
            string s = lang.Trim().ToLowerInvariant();
            if (s.StartsWith("de")) return "de";
            if (s.StartsWith("fr")) return "fr";
            if (s.StartsWith("es")) return "es";
            if (s.StartsWith("it")) return "it";
            return "en";
        }

        public static void LoadSaved()
        {
            string found = ReadReg(Registry.CurrentUser) ?? ReadReg(Registry.LocalMachine);
            _lang = Normalize(found);
        }

        public static void SetLanguage(string lang, bool persist = true)
        {
            string norm = Normalize(lang);
            if (persist) WriteUserReg(norm);
            if (_lang == norm) return;
            _lang = norm;
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void Toggle()
        {
            int idx = 0;
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (SupportedLanguages[i].Code == _lang) { idx = i; break; }
            }
            SetLanguage(SupportedLanguages[(idx + 1) % SupportedLanguages.Length].Code, true);
        }

        private static string ReadReg(RegistryKey root)
        {
            try
            {
                using (var key = root.OpenSubKey(RegSubKey, false))
                {
                    return key?.GetValue(RegValueName) as string;
                }
            }
            catch
            {
                return null;
            }
        }

        private static void WriteUserReg(string lang)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RegSubKey))
                {
                    key?.SetValue(RegValueName, lang, RegistryValueKind.String);
                }
            }
            catch { }
        }
    }
}
