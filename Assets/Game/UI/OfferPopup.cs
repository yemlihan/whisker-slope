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

        protected override Vector2 CardSize { get { return new Vector2(940, 1380); } }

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

            var title = UIB.Banner(card, "Title", "offer.title", 820, 150, UIC.Orange, 66);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 70, 820, 150);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            var pill = UIB.Img(card, "TimerPill", UISprites.Rounded(null, Color.white, new Color(0.9f, 0.95f, 1f, 1f), UIC.Navy), Color.white, false);
            UIB.At(pill.rectTransform, 0.5f, 1f, 0, -110, 560, 84);
            timer = UIB.LText(pill.transform, "T", "offer.ends", 40, UIC.Navy, TextAnchor.MiddleCenter, false, "");
            UIB.Stretch(timer.GetComponent<RectTransform>());

            // hero: the cat on a pile of coins and gems
            var cat = UIIcons.Make("cat", card, 420);
            UIB.At(cat, 0.5f, 1f, 0, -250, 420, 420);
            var g1 = UIIcons.Make("gem", card, 170); UIB.At(g1, 0.5f, 1f, -300, -560, 170, 170);
            var c1 = UIIcons.Make("coin", card, 150); UIB.At(c1, 0.5f, 1f, 290, -540, 150, 150);
            var g2 = UIIcons.Make("gem", card, 110); UIB.At(g2, 0.5f, 1f, -140, -640, 110, 110);
            var c2 = UIIcons.Make("coin", card, 120); UIB.At(c2, 0.5f, 1f, 130, -650, 120, 120);

            // contents panel
            var panel = UIB.Img(card, "Contents", UISprites.Rounded(null, new Color(0.13f, 0.32f, 0.2f, 1f), new Color(0.07f, 0.2f, 0.12f, 1f), new Color(1f, 0.9f, 0.2f, 1f)), Color.white, false);
            UIB.At(panel.rectTransform, 0.5f, 1f, 0, -700, 800, 260);
            Item(panel.transform, -260, "gem", "500");
            Item(panel.transform, 0, "coin", "5000");
            Item(panel.transform, 260, "chest", "x1");
            var best = UIB.LText(card, "Best", "offer.best", 40, UIC.Gold, TextAnchor.MiddleCenter, true);
            UIB.At(best.GetComponent<RectTransform>(), 0.5f, 1f, 0, -990, 800, 70);

            string price = Services.Iap != null ? Services.Iap.GetLocalizedPrice(Products.StarterPack, "$2.99") : "$2.99";
            var buy = GlossyButton.Create(card, "Buy", BtnColor.Green, null, 640, 160, 64, null, DoBuy, false);
            UIB.At(buy.GetComponent<RectTransform>(), 0.5f, 0f, 0, 80, 640, 160);
            buy.Pulse = true;
            var pt = UIB.Txt(buy.transform, "Price", price, 74, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(pt.rectTransform);
        }

        static void Item(Transform parent, float x, string icon, string text)
        {
            var ic = UIIcons.Make(icon, parent, 120);
            UIB.At(ic, 0.5f, 0.5f, x, 40, 120, 120);
            var t = UIB.Txt(parent, "Amt", text, 60, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(t.rectTransform, 0.5f, 0.5f, x, -75, 240, 80);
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
