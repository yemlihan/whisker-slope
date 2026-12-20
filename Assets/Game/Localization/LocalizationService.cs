using System;
using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Localization
{
    [Serializable] public class LocEntry { public string k; public string v; }
    [Serializable] public class LocFile { public List<LocEntry> entries; }

    public sealed class LocalizationService : ILocalization
    {
        public static readonly string[] Languages =
            { "en", "tr", "es", "pt-BR", "de", "fr", "it", "ru", "ja", "ko", "zh-CN", "zh-TW", "id", "pl", "nl", "vi", "th", "ar" };

        private readonly Dictionary<string, Dictionary<string, string>> _tables = new Dictionary<string, Dictionary<string, string>>();
        private readonly ISaveService _save;
        private string _lang = "en";

        public event Action OnLanguageChanged;

        public LocalizationService(ISaveService save)
        {
            _save = save;
            LoadAll();
            string saved = (_save != null && _save.Data != null) ? _save.Data.language : "";
            string canon = Canonical(saved);
            _lang = canon != null ? canon : DetectSystemLanguage();
        }

        public string Language { get { return _lang; } }
        public bool IsRtl { get { return _lang == "ar"; } }
        public IReadOnlyList<string> SupportedLanguages { get { return Languages; } }

        public void SetLanguage(string code)
        {
            string canon = Canonical(code);
            string persist;
            if (canon == null) { canon = DetectSystemLanguage(); persist = ""; }   // ""/"auto"/unknown = follow system
            else persist = canon;
            if (_save != null && _save.Data != null)
            {
                _save.Data.language = persist;
                _save.Save();
            }
            if (canon == _lang) return;
            _lang = canon;
            if (OnLanguageChanged != null) OnLanguageChanged();
        }

        public string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string v;
            Dictionary<string, string> t;
            if (_tables.TryGetValue(_lang, out t) && t.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            if (_lang != "en" && _tables.TryGetValue("en", out t) && t.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            return key;
        }

        public string T(string key, params object[] args)
        {
            string s = T(key);
            if (args == null || args.Length == 0) return s;
            try { return string.Format(s, args); }
            catch (FormatException) { return s; }
        }

        private static string Canonical(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            for (int i = 0; i < Languages.Length; i++)
                if (string.Equals(Languages[i], code, StringComparison.OrdinalIgnoreCase)) return Languages[i];
            return null;
        }

        public static string DetectSystemLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.English: return "en";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt-BR";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Chinese: return "zh-CN";
                case SystemLanguage.ChineseSimplified: return "zh-CN";
                case SystemLanguage.ChineseTraditional: return "zh-TW";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Polish: return "pl";
                case SystemLanguage.Dutch: return "nl";
                case SystemLanguage.Vietnamese: return "vi";
                case SystemLanguage.Thai: return "th";
                case SystemLanguage.Arabic: return "ar";
                default: return "en";
            }
        }

        private void LoadAll()
        {
            TextAsset[] assets = Resources.LoadAll<TextAsset>("Localization");
            for (int i = 0; i < assets.Length; i++)
            {
                TextAsset a = assets[i];
                if (a == null) continue;
                int dot = a.name.IndexOf('.');
                if (dot <= 0 || dot >= a.name.Length - 1) continue;
                string lang = Canonical(a.name.Substring(dot + 1));
                if (lang == null) continue;
                string json = a.text;
                if (!string.IsNullOrEmpty(json) && json[0] == '\uFEFF') json = json.Substring(1);
                LocFile f;
                try { f = JsonUtility.FromJson<LocFile>(json); }
                catch (Exception e) { Debug.LogWarning("[Loc] bad file " + a.name + ": " + e.Message); continue; }
                if (f == null || f.entries == null) continue;
                Dictionary<string, string> table;
                if (!_tables.TryGetValue(lang, out table)) { table = new Dictionary<string, string>(); _tables[lang] = table; }
                for (int j = 0; j < f.entries.Count; j++)
                {
                    LocEntry e = f.entries[j];
                    if (e != null && !string.IsNullOrEmpty(e.k)) table[e.k] = e.v ?? "";
                }
            }
        }
    }
}
