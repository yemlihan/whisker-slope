// Whisker Slope - Daily reward and Settings popups.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class DailyPopup : PopupBase
    {
        bool busy;
        protected override Vector2 CardSize { get { return new Vector2(980, 1380); } }

        protected override void Build(RectTransform card)
        {
            var title = UIB.Banner(card, "Title", "daily.title", 760, 130, UIC.Purple, 58);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 760, 120);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            var daily = ServicesExt.Daily;
            int today = daily != null ? Mathf.Clamp(daily.TodayIndex, 0, 6) : 0;
            bool can = daily != null && daily.CanClaim;

            // 3 columns x 2 rows, then the big day 7 across the bottom
            float cw = 270f, ch = 250f, gap = 20f;
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                float cx = (col - 1) * (cw + gap);
                float cy = -160f - row * (ch + gap);
                MakeDay(card, i, cx, cy, cw, ch, today, can);
            }
            MakeDay(card, 6, 0f, -160f - 2f * (ch + gap), cw * 3f + gap * 2f, 200f, today, can);

            var claim = GlossyButton.Create(card, "Claim", BtnColor.Green, can ? "daily.claim" : "daily.claimed", 700, 150, 60, null, DoClaim, false);
            UIB.At(claim.GetComponent<RectTransform>(), 0.5f, 0f, 0, 215, 700, 150);
            claim.Interactable = can;
            claim.Pulse = can;

            var dbl = GlossyButton.Create(card, "Double", BtnColor.Purple, "daily.double", 700, 110, 42, null, DoDouble, false);
            UIB.At(dbl.GetComponent<RectTransform>(), 0.5f, 0f, 0, 70, 700, 110);
            dbl.Interactable = can && Services.Ads != null;
        }

        void MakeDay(RectTransform card, int i, float cx, float cy, float w, float h, int today, bool can)
        {
            bool claimed = i < today;
            bool isToday = (i == today);
            Color baseC = claimed ? new Color(0.74f, 0.82f, 0.76f, 1f) : (isToday ? new Color(0.62f, 0.9f, 0.45f, 1f) : (i == 6 ? new Color(1f, 0.86f, 0.4f, 1f) : new Color(0.82f, 0.9f, 1f, 1f)));
            var p = UIB.Img(card, "Day" + i, UISprites.Rounded(null, UIC.Lighten(baseC, 0.2f), baseC, isToday ? UIC.Orange : UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 1f, cx, cy, w, h);
            p.rectTransform.pivot = new Vector2(0.5f, 1f);
            var dt = UIB.LText(p.transform, "Day", "daily.day", 34, UIC.Navy, TextAnchor.MiddleCenter, false, i + 1);
            UIB.At(dt.GetComponent<RectTransform>(), 0.5f, 1f, 0, -8, w - 100, 44);

            string kind = "coin";
            int amount = 0;
            if (ServicesExt.Daily != null)
            {
                var rw = ServicesExt.Daily.RewardFor(i);
                kind = rw.type == CurrencyType.Gem ? "gem" : "coin";
                amount = rw.amount;
            }
            if (i == 6)
            {
                // wide tile: icon left, amount right, labels stacked on top (no overlaps)
                var ic7 = UIIcons.Make(kind, p.transform, 110);
                UIB.At(ic7, 0.5f, 0f, -170, 24, 110, 110);
                var at7 = UIB.Txt(p.transform, "Amt", amount.ToString(), 56, Color.white, TextAnchor.MiddleCenter, true);
                UIB.At(at7.rectTransform, 0.5f, 0f, 90, 34, 420, 90);
                var bp = UIB.LText(p.transform, "Big", "daily.big_prize", 32, UIC.Red, TextAnchor.MiddleCenter, false);
                UIB.At(bp.GetComponent<RectTransform>(), 0.5f, 1f, 0, -52, w - 200, 44);
            }
            else
            {
                var ic = UIIcons.Make(kind, p.transform, 96);
                UIB.At(ic, 0.5f, 0.5f, 0, 0, 96, 96);
                var at = UIB.Txt(p.transform, "Amt", amount.ToString(), 40, Color.white, TextAnchor.MiddleCenter, true);
                UIB.At(at.rectTransform, 0.5f, 0f, 0, 14, w - 20, 60);
            }
            if (!claimed && !isToday)
            {
                var lk = UIIcons.Make("lock", p.transform, 62);
                UIB.At(lk, 1f, 1f, -8, -8, 62, 62);
            }
            if (claimed)
            {
                var ck = UIIcons.Make("check", p.transform, 90);
                UIB.At(ck, 1f, 0f, -6, 6, 90, 90);
            }
        }

        void DoClaim()
        {
            if (busy || ServicesExt.Daily == null || !ServicesExt.Daily.CanClaim) return;
            busy = true;
            var rd = BuildReward(1);
            ServicesExt.Daily.Claim(false);
            var root = ui;
            Close();
            if (root != null) root.OpenPopup<RewardPopup>(rd);
        }

        RewardData BuildReward(int mult)
        {
            var rd = new RewardData();
            var daily = ServicesExt.Daily;
            if (daily == null) return rd;
            int idx = Mathf.Clamp(daily.TodayIndex, 0, 6);
            var rw = daily.RewardFor(idx);
            if (idx == 6)
            {
                // big prize: coins bonus is the main line, gems the extra line
                rd.kind = "coin";
                rd.amount = WhiskerSlope.Meta.DailyReward.BigPrizeBonusCoins * mult;
                rd.gems = rw.amount;
            }
            else
            {
                rd.kind = rw.type == CurrencyType.Gem ? "gem" : "coin";
                rd.amount = rw.type == CurrencyType.Gem ? rw.amount : rw.amount * mult;
            }
            return rd;
        }

        void DoDouble()
        {
            if (busy || ServicesExt.Daily == null || !ServicesExt.Daily.CanClaim || Services.Ads == null) return;
            busy = true;
            Services.Ads.ShowRewarded("daily_double", ok =>
            {
                RewardData rd = null;
                var root = UIRoot.Instance;
                if (ok && ServicesExt.Daily != null && ServicesExt.Daily.CanClaim)
                {
                    rd = BuildReward(2);
                    ServicesExt.Daily.Claim(true);
                }
                if (this != null)
                {
                    if (ok) Close();
                    else busy = false;
                }
                if (rd != null && root != null) root.OpenPopup<RewardPopup>(rd);
            });
        }
    }

    public class SettingsPopup : PopupBase
    {
        static readonly string[] FallbackLangs = { "en", "tr", "es", "pt-BR", "de", "fr", "it", "ru", "ja", "ko", "zh-CN", "zh-TW", "id", "pl", "nl", "vi", "th", "ar" };
        readonly List<string> codes = new List<string>();
        class LangRow { public Image bg, radio, dot; }
        readonly List<LangRow> langButtons = new List<LangRow>();

        protected override Vector2 CardSize { get { return new Vector2(960, 1500); } }

        static readonly Color RowTop = new Color(0.97f, 0.98f, 1f, 1f);
        static readonly Color RowBottom = new Color(0.86f, 0.91f, 0.98f, 1f);

        RectTransform RowPanel(RectTransform card, string name, float y, float h, string iconKind, Color iconColor)
        {
            var p = UIB.Img(card, name, UISprites.Soft("srow", 36, new Color(0.93f, 0.96f, 1f, 1f), true), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 1f, 0, y, 840, h);
            var disc = UIB.Img(p.transform, "IconBg", UISprites.FlatCircle(iconColor), Color.white, false);
            UIB.At(disc.rectTransform, 0f, 1f, 24, -(h - 76f) * 0.5f, 76, 76);
            var ic = UIIcons.Make(iconKind, disc.transform, 48);
            UIB.At(ic, 0.5f, 0.5f, 0, 0, 48, 48);
            return p.rectTransform;
        }

        protected override void Build(RectTransform card)
        {
            var save = Services.Save != null ? Services.Save.Data : null;
            var title = UIB.Banner(card, "Title", "settings.title", 600, 120, UIC.Blue, UIType.H1);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 600, 120);
            title.raycastTarget = true;
            int statTaps = 0;
            var stb = title.gameObject.AddComponent<Button>(); stb.transition = Selectable.Transition.None;
            stb.onClick.AddListener(() => { if (++statTaps >= 7) { statTaps = 0; ui.OpenPopup<StatsPopup>(); } });
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            float y = -110f;
            ToggleRow(card, "settings.music", "play", UIC.Purple, save != null && save.musicOn, y, v => { if (save != null) { save.musicOn = v; Services.Save.Save(); } });
            y -= 118f;
            ToggleRow(card, "settings.sound", "bolt", UIC.Orange, save != null && save.soundOn, y, v => { if (save != null) { save.soundOn = v; Services.Save.Save(); } });
            y -= 118f;
            ToggleRow(card, "settings.vibration", "paw", UIC.Green, save != null && save.vibrationOn, y, v => { if (save != null) { save.vibrationOn = v; Services.Save.Save(); } });
            y -= 134f;

            // sensitivity: label row + slider
            var sp = RowPanel(card, "SensRow", y, 160, "gear", UIC.Blue);
            var disc0 = sp.Find("IconBg");
            if (disc0 != null) UIB.At(disc0.GetComponent<RectTransform>(), 0f, 1f, 24, -14, 76, 76);
            var sl = UIB.LText(sp, "SensLabel", "settings.sensitivity", UIType.Body, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(sl.GetComponent<RectTransform>(), 0f, 1f, 120, -14, 680, 76);
            var slider = SliderW.Create(sp, "Sens", 740, 26, save != null ? save.controlSensitivity : 0.5f);
            UIB.At(slider.GetComponent<RectTransform>(), 0.5f, 0f, 0, 36, 740, 26);
            slider.Value = save != null ? save.controlSensitivity : 0.5f;
            slider.OnChanged = v => { if (save != null) { save.controlSensitivity = v; Services.Save.Save(); } };
            if (UIB.Rtl) UIB.MirrorIfRtl(sl.GetComponent<RectTransform>());
            y -= 184f;

            var ll = UIB.LText(card, "LangLabel", "settings.language", UIType.Body, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(ll.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 820, 56);
            UIB.MirrorIfRtl(ll.GetComponent<RectTransform>());
            y -= 66f;

            // language list
            if (Services.Loc != null && Services.Loc.SupportedLanguages != null && Services.Loc.SupportedLanguages.Count > 0)
            {
                for (int i = 0; i < Services.Loc.SupportedLanguages.Count; i++) codes.Add(Services.Loc.SupportedLanguages[i]);
            }
            else codes.AddRange(FallbackLangs);

            var sr = UIB.Scroll(card, "Langs", true);
            var srt = sr.GetComponent<RectTransform>();
            UIB.At(srt, 0.5f, 1f, 0, y, 840, 520);
            srt.pivot = new Vector2(0.5f, 1f);
            var bg = UIB.Img(srt, "ListBg", UISprites.Soft("srow", 36, new Color(0.93f, 0.96f, 1f, 1f), true), Color.white, false);
            UIB.Stretch(bg.rectTransform);
            bg.rectTransform.SetAsFirstSibling();
            float rowH = 68f;
            sr.content.sizeDelta = new Vector2(0, codes.Count * (rowH + 8f) + 8f);
            for (int i = 0; i < codes.Count; i++)
            {
                string code = codes[i];
                var row = UIB.Img(sr.content, "L_" + code, UISprites.Soft("slrow", 28, Color.white, true), Color.white, true);
                var brt = row.rectTransform;
                brt.anchorMin = new Vector2(0.5f, 1f);
                brt.anchorMax = new Vector2(0.5f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.anchoredPosition = new Vector2(0, -8f - i * (rowH + 8f));
                brt.sizeDelta = new Vector2(760, rowH);
                GlossyButton.Attach(row, () => PickLang(code));
                var lt = UIB.LText(row.transform, "Label", "lang." + code, 32, UIC.Navy, TextAnchor.MiddleLeft, false);
                var lrt = lt.GetComponent<RectTransform>();
                UIB.Stretch(lrt);
                lrt.offsetMin = new Vector2(34, 4); lrt.offsetMax = new Vector2(-110, -4);
                var radio = UIB.Img(row.transform, "Radio", UISprites.Circle("wc_plain", Color.white, Color.white, Color.white), new Color(0.74f, 0.8f, 0.88f, 1f), false);
                UIB.At(radio.rectTransform, 1f, 0.5f, -26, 0, 46, 46);
                var inner = UIB.Img(radio.transform, "Inner", UISprites.Circle("wc_plain", Color.white, Color.white, Color.white), Color.white, false);
                UIB.At(inner.rectTransform, 0.5f, 0.5f, 0, 0, 34, 34);
                var dot = UIB.Img(radio.transform, "Dot", UISprites.Circle("wc_plain", Color.white, Color.white, Color.white), UIC.Green, false);
                UIB.At(dot.rectTransform, 0.5f, 0.5f, 0, 0, 20, 20);
                UIB.MirrorIfRtl(lrt);
                langButtons.Add(new LangRow { bg = row, radio = radio, dot = dot });
            }
            RefreshLangs();

            // bottom buttons
            var priv = GlossyButton.Create(card, "Privacy", BtnColor.Blue, "settings.privacy", 250, 84, 26, null, () => Application.OpenURL("https://canary-ocelot-737.notion.site/Whisker-Slope-Privacy-Policy-Gizlilik-Politikas-43fffd4c9ecd819bad45e4fa295bb36f"), false);
            UIB.At(priv.GetComponent<RectTransform>(), 0.5f, 0f, -295, 50, 250, 84);
            var rest = GlossyButton.Create(card, "Restore", BtnColor.Orange, "settings.restore", 330, 84, 26, null, DoRestore, false);
            UIB.At(rest.GetComponent<RectTransform>(), 0.5f, 0f, 0, 50, 330, 84);
            var sup = GlossyButton.Create(card, "Support", BtnColor.Blue, "settings.support", 250, 84, 26, null, () => Application.OpenURL("https://canary-ocelot-737.notion.site/Whisker-Slope-Support-Destek-43fffd4c9ecd812690a6e43bcebb2032"), false);
            UIB.At(sup.GetComponent<RectTransform>(), 0.5f, 0f, 295, 50, 250, 84);
        }

        void ToggleRow(RectTransform card, string key, string iconKind, Color iconColor, bool initial, float y, Action<bool> onChange)
        {
            var p = RowPanel(card, "Row_" + key, y, 104, iconKind, iconColor);
            var lt = UIB.LText(p, "Label", key, UIType.Body, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(lt.GetComponent<RectTransform>(), 0f, 0.5f, 120, 0, 480, 80);
            var tg = ToggleW.Create(p, "Tg_" + key, 150, 76, initial);
            UIB.At(tg.GetComponent<RectTransform>(), 1f, 0.5f, -28, 0, 150, 76);
            tg.OnChanged = onChange;
            if (UIB.Rtl)
            {
                UIB.MirrorIfRtl(lt.GetComponent<RectTransform>());
                UIB.MirrorIfRtl(tg.GetComponent<RectTransform>());
            }
        }

        void PickLang(string code)
        {
            if (Services.Loc != null) Services.Loc.SetLanguage(code);
            if (Services.Save != null && Services.Save.Data != null)
            {
                Services.Save.Data.language = code;
                Services.Save.Save();
            }
            RefreshLangs();
        }

        void RefreshLangs()
        {
            string cur = Services.Loc != null ? Services.Loc.Language : "en";
            for (int i = 0; i < langButtons.Count; i++)
            {
                bool sel = codes[i] == cur;
                var r = langButtons[i];
                r.bg.color = sel ? new Color(0.86f, 0.97f, 0.87f, 1f) : Color.white;
                r.radio.color = sel ? UIC.Green : new Color(0.74f, 0.8f, 0.88f, 1f);
                r.dot.gameObject.SetActive(sel);
                r.dot.color = UIC.Green;
            }
        }

        void DoRestore()
        {
            if (Services.Iap == null) { ui.Toast(Services.T("settings.restore_fail")); return; }
            Services.Iap.RestorePurchases(ok =>
            {
                if (UIRoot.Instance != null) UIRoot.Instance.Toast(Services.T(ok ? "settings.restore_done" : "settings.restore_fail"));
            });
        }
    }
}
