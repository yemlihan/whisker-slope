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
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 760, 130);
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
            MakeDay(card, 6, 0f, -160f - 2f * (ch + gap), cw * 3f + gap * 2f, 230f, today, can);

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
            UIB.At(dt.GetComponent<RectTransform>(), 0.5f, 1f, 0, -10, w - 20, 56);

            string kind = "coin";
            int amount = 0;
            if (ServicesExt.Daily != null)
            {
                var rw = ServicesExt.Daily.RewardFor(i);
                kind = rw.type == CurrencyType.Gem ? "gem" : "coin";
                amount = rw.amount;
            }
            float isz = (i == 6) ? 120f : 96f;
            var ic = UIIcons.Make(kind, p.transform, isz);
            UIB.At(ic, 0.5f, 0.5f, 0, 10, isz, isz);
            var at = UIB.Txt(p.transform, "Amt", amount.ToString(), 40, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(at.rectTransform, 0.5f, 0f, 0, 14, w - 20, 60);
            if (i == 6)
            {
                var bp = UIB.LText(p.transform, "Big", "daily.big_prize", 34, UIC.Red, TextAnchor.MiddleCenter, false);
                UIB.At(bp.GetComponent<RectTransform>(), 0.5f, 1f, 0, -62, w - 20, 50);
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
            ServicesExt.Daily.Claim(false);
            Close();
        }

        void DoDouble()
        {
            if (busy || ServicesExt.Daily == null || !ServicesExt.Daily.CanClaim || Services.Ads == null) return;
            busy = true;
            Services.Ads.ShowRewarded("daily_double", ok =>
            {
                if (ok && ServicesExt.Daily != null && ServicesExt.Daily.CanClaim) ServicesExt.Daily.Claim(true);
                if (this != null)
                {
                    if (ok) Close();
                    else busy = false;
                }
            });
        }
    }

    public class SettingsPopup : PopupBase
    {
        static readonly string[] FallbackLangs = { "en", "tr", "es", "pt-BR", "de", "fr", "it", "ru", "ja", "ko", "zh-CN", "zh-TW", "id", "pl", "nl", "vi", "th", "ar" };
        readonly List<string> codes = new List<string>();
        readonly List<GlossyButton> langButtons = new List<GlossyButton>();

        protected override Vector2 CardSize { get { return new Vector2(960, 1640); } }

        protected override void Build(RectTransform card)
        {
            var save = Services.Save != null ? Services.Save.Data : null;
            var title = UIB.Banner(card, "Title", "settings.title", 640, 140, UIC.Blue, 70);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 60, 640, 140);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            float y = -130f;
            ToggleRow(card, "settings.music", save != null && save.musicOn, y, v => { if (save != null) { save.musicOn = v; Services.Save.Save(); } });
            y -= 110f;
            ToggleRow(card, "settings.sound", save != null && save.soundOn, y, v => { if (save != null) { save.soundOn = v; Services.Save.Save(); } });
            y -= 110f;
            ToggleRow(card, "settings.vibration", save != null && save.vibrationOn, y, v => { if (save != null) { save.vibrationOn = v; Services.Save.Save(); } });
            y -= 120f;

            var sl = UIB.LText(card, "SensLabel", "settings.sensitivity", 44, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(sl.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 820, 60);
            UIB.MirrorIfRtl(sl.GetComponent<RectTransform>());
            y -= 80f;
            var slider = SliderW.Create(card, "Sens", 780, 36, save != null ? save.controlSensitivity : 0.5f);
            UIB.At(slider.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 780, 36);
            slider.Value = save != null ? save.controlSensitivity : 0.5f;
            slider.OnChanged = v => { if (save != null) { save.controlSensitivity = v; Services.Save.Save(); } };
            y -= 80f;

            var ll = UIB.LText(card, "LangLabel", "settings.language", 44, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(ll.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 820, 60);
            UIB.MirrorIfRtl(ll.GetComponent<RectTransform>());
            y -= 70f;

            // language list
            if (Services.Loc != null && Services.Loc.SupportedLanguages != null && Services.Loc.SupportedLanguages.Count > 0)
            {
                for (int i = 0; i < Services.Loc.SupportedLanguages.Count; i++) codes.Add(Services.Loc.SupportedLanguages[i]);
            }
            else codes.AddRange(FallbackLangs);

            var sr = UIB.Scroll(card, "Langs", true);
            var srt = sr.GetComponent<RectTransform>();
            UIB.At(srt, 0.5f, 1f, 0, y, 820, 560);
            srt.pivot = new Vector2(0.5f, 1f);
            var bg = UIB.Img(srt, "ListBg", UISprites.Rounded(null, new Color(0.9f, 0.93f, 0.98f, 1f), new Color(0.84f, 0.88f, 0.95f, 1f), UIC.Navy), Color.white, false);
            UIB.Stretch(bg.rectTransform);
            bg.rectTransform.SetAsFirstSibling();
            float rowH = 84f;
            sr.content.sizeDelta = new Vector2(0, codes.Count * (rowH + 8f) + 8f);
            for (int i = 0; i < codes.Count; i++)
            {
                string code = codes[i];
                var b = GlossyButton.Create(sr.content, "L_" + code, BtnColor.Gray, null, 760, rowH, 40, null, () => PickLang(code), false);
                var brt = b.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 1f);
                brt.anchorMax = new Vector2(0.5f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.anchoredPosition = new Vector2(0, -8f - i * (rowH + 8f));
                brt.sizeDelta = new Vector2(760, rowH);
                var lt = UIB.LText(b.transform, "Label", "lang." + code, 40, Color.white, TextAnchor.MiddleCenter, true);
                UIB.Stretch(lt.GetComponent<RectTransform>());
                langButtons.Add(b);
            }
            RefreshLangs();

            // bottom buttons
            var priv = GlossyButton.Create(card, "Privacy", BtnColor.Blue, "settings.privacy", 270, 120, 32, null, () => Application.OpenURL("https://example.com/privacy"), false); // TODO: real privacy policy URL
            UIB.At(priv.GetComponent<RectTransform>(), 0.5f, 0f, -290, 50, 270, 120);
            var rest = GlossyButton.Create(card, "Restore", BtnColor.Orange, "settings.restore", 270, 120, 32, null, DoRestore, false);
            UIB.At(rest.GetComponent<RectTransform>(), 0.5f, 0f, 0, 50, 270, 120);
            var sup = GlossyButton.Create(card, "Support", BtnColor.Blue, "settings.support", 270, 120, 32, null, () => Application.OpenURL("https://example.com/support"), false); // TODO: real support URL
            UIB.At(sup.GetComponent<RectTransform>(), 0.5f, 0f, 290, 50, 270, 120);
        }

        void ToggleRow(RectTransform card, string key, bool initial, float y, Action<bool> onChange)
        {
            var lt = UIB.LText(card, "Row_" + key, key, 50, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(lt.GetComponent<RectTransform>(), 0.5f, 1f, -110, y, 560, 90);
            var tg = ToggleW.Create(card, "Tg_" + key, 170, 84, initial);
            UIB.At(tg.GetComponent<RectTransform>(), 0.5f, 1f, 290, y - 3, 170, 84);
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
                langButtons[i].SetSprite(UISprites.Button(sel ? BtnColor.Green : BtnColor.Gray));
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
