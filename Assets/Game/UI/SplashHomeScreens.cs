// Whisker Slope - Splash, Consent, Home screens.
using System;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class SplashScreen : ScreenBase
    {
        ProgressBar bar;
        RectTransform catRt, trayRt;
        float t;
        bool done;
        const float Dur = 1.5f;

        protected override void Build()
        {
            UIB.GradientBg(Rt, new Color(0.36f, 0.68f, 0.98f, 1f), new Color(0.80f, 0.93f, 1f, 1f), 1f);
            // your own painted splash (Gemini) goes to Resources/UI/splash_bg.png and replaces the drawn scene below
            Sprite art = Resources.Load<Sprite>("UI/splash_bg");
            if (art != null)
            {
                var bgArt = UIB.Img(Rt, "SplashArt", art, Color.white, false);
                UIB.Stretch(bgArt.rectTransform);
                var fit = bgArt.gameObject.AddComponent<AspectRatioFitter>();   // cover the screen without stretching
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.rect.width / art.rect.height;
                bgArt.rectTransform.SetSiblingIndex(1);
            }
            else
            {
                var d1 = UIB.Img(Safe, "Drift1", UISprites.Gradient(Color.white, new Color(0.86f, 0.94f, 1f, 1f)), Color.white, false);
                UIB.At(d1.rectTransform, 0.5f, 0f, 120, 300, 2200, 1100);
                d1.rectTransform.localRotation = Quaternion.Euler(0, 0, 16f);
                var d2 = UIB.Img(Safe, "Drift2", UISprites.Gradient(new Color(0.93f, 0.97f, 1f, 1f), new Color(0.78f, 0.89f, 1f, 1f)), Color.white, false);
                UIB.At(d2.rectTransform, 0.5f, 0f, -260, -140, 2200, 800);
                d2.rectTransform.localRotation = Quaternion.Euler(0, 0, 9f);
            }

            // two-line logo in the empty sky: gold + ice blue, fat navy outline
            var l1 = UIB.Txt(Safe, "LogoTop", "WHISKER", 190, new Color(1f, 0.78f, 0.12f, 1f), TextAnchor.MiddleCenter, true);
            UIB.At(l1.rectTransform, 0.5f, 1f, 0, -250, 1000, 230);
            var l2 = UIB.Txt(Safe, "LogoBottom", "SLOPE", 240, new Color(0.30f, 0.74f, 1f, 1f), TextAnchor.MiddleCenter, true);
            UIB.At(l2.rectTransform, 0.5f, 1f, 0, -470, 1000, 290);
            foreach (var t in new[] { l1, l2 })
            {
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.04f, 0.12f, 0.3f, 0.55f);
                sh.effectDistance = new Vector2(0, -16);
            }

            if (art == null)
            {
                var trayImg = UIB.Img(Safe, "Tray", UISprites.Rounded(null, new Color(0.86f, 0.88f, 0.92f, 1f), new Color(0.6f, 0.64f, 0.72f, 1f), UIC.Navy), Color.white, false);
                UIB.At(trayImg.rectTransform, 0.5f, 0.5f, 0, -320, 620, 130);
                trayImg.rectTransform.localRotation = Quaternion.Euler(0, 0, -6f);
                catRt = UIIcons.Make("cat", Safe, 520);
                UIB.At(catRt, 0.5f, 0.5f, 0, -80, 520, 520);
                catRt.localRotation = Quaternion.Euler(0, 0, -6f);
                trayRt = trayImg.rectTransform;
            }
            var tag = UIB.LText(Safe, "Tagline", "splash.tagline", 52, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(tag.GetComponent<RectTransform>(), 0.5f, 0f, 0, 400, 900, 90);
            var load = UIB.LText(Safe, "Loading", "generic.loading", 40, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(load.GetComponent<RectTransform>(), 0.5f, 0f, 0, 290, 700, 60);
            bar = ProgressBar.Create(Safe, "Bar", 700, 54, UIC.Green);
            UIB.At(bar.GetComponent<RectTransform>(), 0.5f, 0f, 0, 220, 700, 54);
        }

        public override void OnShow() { t = 0f; done = false; if (bar != null) bar.Value = 0f; }

        void Update()
        {
            if (done) return;
            t += Time.unscaledDeltaTime;
            if (catRt != null) { float bob = Mathf.Sin(t * 4f) * 14f; catRt.anchoredPosition = new Vector2(0, -80 + bob); }
            if (bar != null) bar.Value = Mathf.Clamp01(t / Dur);
            if (t >= Dur)
            {
                done = true;
                ui.OnSplashDone();
            }
        }
    }

    public class ConsentPopup : PopupBase
    {
        protected override Vector2 CardSize { get { return new Vector2(920, 960); } }
        public override void OnBack() { }

        protected override void Build(RectTransform card)
        {
            var title = UIB.Banner(card, "Title", "consent.title", 700, 130, UIC.Blue, 56);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 60, 700, 130);
            var body = UIB.LText(card, "Body", "consent.body", 42, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(body.GetComponent<RectTransform>(), 0.5f, 0.5f, 0, 40, 800, 520);
            var ok = GlossyButton.Create(card, "Accept", BtnColor.Green, "consent.accept", 640, 170, 64, null, () => { Close(); ui.RunConsent(); }, false);
            UIB.At(ok.GetComponent<RectTransform>(), 0.5f, 0f, 0, 70, 640, 170);
        }
    }

    public class HomeScreen : ScreenBase
    {
        LocText levelText;
        GameObject dot;
        float dotT;

        protected override void Build()
        {
            // transparent: 3D menu stage shows through
            var coins = CounterPill.Create(Safe, "Coins", "coin", 320, 96, true);
            UIB.At(coins.GetComponent<RectTransform>(), 0f, 1f, 70, -24, 320, 96);
            UIB.MirrorIfRtl(coins.GetComponent<RectTransform>());
            var gems = CounterPill.Create(Safe, "Gems", "gem", 280, 96, true);
            UIB.At(gems.GetComponent<RectTransform>(), 0f, 1f, 430, -24, 280, 96);
            UIB.MirrorIfRtl(gems.GetComponent<RectTransform>());

            var set = GlossyButton.Create(Safe, "Settings", BtnColor.Gray, null, 110, 110, 40, "gear", () => ui.OpenPopup<SettingsPopup>(), false);
            UIB.At(set.GetComponent<RectTransform>(), 1f, 1f, -20, -16, 110, 110);
            UIB.MirrorIfRtl(set.GetComponent<RectTransform>());

            var rib = UIB.Banner(Safe, "LevelRibbon", null, 560, 130, UIC.Orange, 70);
            UIB.At(rib.rectTransform, 0.5f, 1f, 0, -220, 560, 130);
            levelText = UIB.LText(rib.transform, "Label", "home.level", 70, Color.white, TextAnchor.MiddleCenter, true, 1);
            UIB.Stretch(levelText.GetComponent<RectTransform>());

            var play = GlossyButton.Create(Safe, "Play", BtnColor.Green, "home.play", 740, 250, 110, "play", () => ui.Show<MapScreen>(), false);
            UIB.At(play.GetComponent<RectTransform>(), 0.5f, 0f, 0, 230, 740, 250);
            play.Pulse = true;

            var shop = GlossyButton.Create(Safe, "Shop", BtnColor.Orange, "home.shop", 200, 220, 34, "shop", () => ui.Show<ShopScreen>(), true);
            UIB.At(shop.GetComponent<RectTransform>(), 1f, 0.5f, -24, 120, 200, 220);
            UIB.MirrorIfRtl(shop.GetComponent<RectTransform>());
            var gar = GlossyButton.Create(Safe, "Garage", BtnColor.Blue, "home.garage", 200, 220, 34, "garage", () => ui.Show<GarageScreen>(), true);
            UIB.At(gar.GetComponent<RectTransform>(), 1f, 0.5f, -24, -130, 200, 220);
            UIB.MirrorIfRtl(gar.GetComponent<RectTransform>());
            var daily = GlossyButton.Create(Safe, "Daily", BtnColor.Purple, "home.daily", 200, 220, 34, "daily", () => ui.OpenPopup<DailyPopup>(), true);
            UIB.At(daily.GetComponent<RectTransform>(), 1f, 0.5f, -24, -380, 200, 220);
            UIB.MirrorIfRtl(daily.GetComponent<RectTransform>());

            if (OfferPopup.Available)
            {
                var offer = GlossyButton.Create(Safe, "Offer", BtnColor.Orange, "offer.short", 200, 220, 34, "daily", () => ui.OpenPopup<OfferPopup>(), true);
                UIB.At(offer.GetComponent<RectTransform>(), 0f, 0.5f, 24, 120, 200, 220);
                UIB.MirrorIfRtl(offer.GetComponent<RectTransform>());
                offer.Pulse = true;
            }

            var d = UIB.Img(daily.transform, "Dot", UISprites.FlatCircle(UIC.Red), Color.white, false);
            UIB.At(d.rectTransform, 1f, 1f, 14, 14, 54, 54);
            dot = d.gameObject;
        }

        public override void Refresh()
        {
            if (levelText != null) levelText.SetKey("home.level", UIData.Highest + 1);
        }

        static bool offerShownThisSession;
        public override void OnShow()
        {
            Refresh();
            if (!offerShownThisSession && UIData.Highest >= 1 && OfferPopup.Available)
            {
                offerShownThisSession = true;
                ui.OpenPopup<OfferPopup>();
            }
        }

        void Update()
        {
            if (dot == null) return;
            bool can = ServicesExt.Daily != null && ServicesExt.Daily.CanClaim;
            if (dot.activeSelf != can) dot.SetActive(can);
            if (can)
            {
                dotT += Time.unscaledDeltaTime;
                float s = 1f + 0.15f * Mathf.Sin(dotT * 6f);
                dot.transform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
