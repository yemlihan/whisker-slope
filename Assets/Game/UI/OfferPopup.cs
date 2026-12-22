// Whisker Slope - limited-time starter offer popup.
using System;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class OfferPopup : PopupBase
    {
        const long WindowSec = 3L * 24 * 3600;     // the offer runs 3 days from the first time it is shown
        LocText timer;
        bool busy;

        protected override Vector2 CardSize { get { return new Vector2(1000, 1780); } }

        public static long SecondsLeft()
        {
            SaveData d = Services.Save != null ? Services.Save.Data : null;
            if (d == null) return 0;
            if (d.offerStartUnix <= 0) return WindowSec;
            long left = d.offerStartUnix + WindowSec - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return left > 0 ? left : 0;
        }

        public static bool Available
        {
            get { return WhiskerSlope.Monetization.ProductGrants.IsAvailable(Products.StarterPack) && SecondsLeft() > 0; }
        }

        protected override void Build(RectTransform card)
        {
            SaveData d = Services.Save != null ? Services.Save.Data : null;
            if (d != null && d.offerStartUnix <= 0) { d.offerStartUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); Services.Save.Save(); }

            var title = UIB.Banner(card, "Title", "offer.title", 900, 170, UIC.Orange, UIType.H1);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 85, 900, 170);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            var pill = UIB.Img(card, "TimerPill", UISprites.Rounded(null, Color.white, new Color(0.9f, 0.95f, 1f, 1f), UIC.Navy), Color.white, false);
            UIB.At(pill.rectTransform, 0.5f, 1f, 0, -120, 580, 84);
            timer = UIB.LText(pill.transform, "T", "offer.ends", UIType.Label, UIC.Navy, TextAnchor.MiddleCenter, false, "");
            UIB.Stretch(timer.GetComponent<RectTransform>());

            // hero: the cat sitting on a pile of coins, gems on both sides
            var cat = UIIcons.Make("cat", card, 620);
            UIB.At(cat, 0.5f, 1f, 0, -215, 620, 620);
            var pile = UIIcons.Make("coins", card, 460);
            UIB.At(pile, 0.5f, 1f, 0, -640, 460, 460);
            var g1 = UIIcons.Make("gem", card, 210); UIB.At(g1, 0.5f, 1f, -370, -800, 210, 210);
            var c1 = UIIcons.Make("coin", card, 190); UIB.At(c1, 0.5f, 1f, 370, -820, 190, 190);

            // contents panel
            var panel = UIB.Img(card, "Contents", UISprites.Rounded(null, new Color(0.13f, 0.32f, 0.2f, 1f), new Color(0.07f, 0.2f, 0.12f, 1f), new Color(1f, 0.9f, 0.2f, 1f)), Color.white, false);
            UIB.At(panel.rectTransform, 0.5f, 1f, 0, -1100, 900, 330);
            Item(panel.transform, -300, "gem", "500");
            Item(panel.transform, 0, "coin", "5000");
            Item(panel.transform, 300, "chest", "x1");
            var best = UIB.LText(card, "Best", "offer.best", UIType.Body, UIC.Gold, TextAnchor.MiddleCenter, true);
            UIB.At(best.GetComponent<RectTransform>(), 0.5f, 1f, 0, -1450, 900, 70);

            string price = Services.Iap != null ? Services.Iap.GetLocalizedPrice(Products.StarterPack, "$2.99") : "$2.99";
            var buy = GlossyButton.Create(card, "Buy", BtnColor.Green, null, 820, 190, UIType.H2, null, DoBuy, false);
            UIB.At(buy.GetComponent<RectTransform>(), 0.5f, 0f, 0, 60, 820, 190);
            buy.Pulse = true;
            var pt = UIB.Txt(buy.transform, "Price", price, UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(pt.rectTransform);
            pt.rectTransform.offsetMin = new Vector2(20, 10);
            pt.rectTransform.offsetMax = new Vector2(-20, -10);
        }

        static void Item(Transform parent, float x, string icon, string text)
        {
            var ic = UIIcons.Make(icon, parent, 180);
            UIB.At(ic, 0.5f, 1f, x, -20, 180, 180);
            var t = UIB.Txt(parent, "Amt", text, UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(t.rectTransform, 0.5f, 0f, x, 20, 280, 100);
        }

        float tick;
        void Update()
        {
            tick += Time.unscaledDeltaTime;
            if (tick < 0.5f || timer == null) return;
            tick = 0f;
            long s = SecondsLeft();
            string t = s >= 86400 ? (s / 86400) + "d " + ((s % 86400) / 3600) + "h" : ((s / 3600) + ":" + ((s % 3600) / 60).ToString("00") + ":" + (s % 60).ToString("00"));
            timer.SetKey("offer.ends", t);
        }

        void DoBuy()
        {
            if (busy) return;
            if (Services.Iap == null) { ui.Toast(Services.T("shop.purchase_fail")); return; }
            busy = true;
            Services.Iap.Purchase(Products.StarterPack, ok =>
            {
                if (UIRoot.Instance != null) UIRoot.Instance.Toast(Services.T(ok ? "shop.purchase_ok" : "shop.purchase_fail"));
                if (this != null) { busy = false; if (ok) Close(); }
            });
        }
    }
}
