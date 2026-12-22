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
}
