// Whisker Slope - Pause, Oops (crash) and Level Complete popups.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class PausePopup : PopupBase
    {
        protected override Vector2 CardSize { get { return new Vector2(860, 900); } }

        protected override void Build(RectTransform card)
        {
            var title = UIB.Banner(card, "Title", "pause.title", 600, 130, UIC.Blue, 70);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 60, 600, 130);

            var resume = GlossyButton.Create(card, "Resume", BtnColor.Green, "pause.resume", 640, 180, 70, "play", DoResume, false);
            UIB.At(resume.GetComponent<RectTransform>(), 0.5f, 1f, 0, -150, 640, 180);
            var retry = GlossyButton.Create(card, "Retry", BtnColor.Orange, "pause.retry", 640, 160, 60, "retry", () => { ui.RetryLevel(); }, false);
            UIB.At(retry.GetComponent<RectTransform>(), 0.5f, 1f, 0, -360, 640, 160);
            var home = GlossyButton.Create(card, "Home", BtnColor.Blue, "pause.home", 640, 160, 60, "home", () => { ui.GoHome(null); }, false);
            UIB.At(home.GetComponent<RectTransform>(), 0.5f, 1f, 0, -550, 640, 160);
        }

        void DoResume()
        {
            Close();
            if (Services.Flow != null) Services.Flow.Resume();
        }

        public override void OnBack() { DoResume(); }
    }

    public class OopsPopup : PopupBase
    {
        LevelResult r;
        protected override Vector2 CardSize { get { return new Vector2(860, OopsHeight()); } }
        float OopsHeight()
        {
            float h = 360f + 220f + 120f + 120f + 60f;
            if (Services.Flow != null && Services.Flow.CanContinueThisRun && Services.Ads != null) h += 160f;
            if (ServicesExt.Progress != null && Data is LevelResult && ServicesExt.Progress.ShouldOfferHelp(((LevelResult)Data).levelIndex) && Services.Ads != null) h += 150f;
            return h;
        }
        public override void OnBack() { }

        protected override void Build(RectTransform card)
        {
            if (Data is LevelResult) r = (LevelResult)Data;
            var title = UIB.Banner(card, "Title", "oops.title", 600, 140, UIC.Red, UIType.H1);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 70, 600, 140);

            int pct = Mathf.RoundToInt(Mathf.Clamp01(r.progress) * 100f);
            var pt = UIB.LText(card, "Pct", "oops.progress", 110, UIC.Orange, TextAnchor.MiddleCenter, true, pct);
            UIB.At(pt.GetComponent<RectTransform>(), 0.5f, 1f, 0, -110, 500, 130);
            var bar = ProgressBar.Create(card, "Bar", 600, 44, UIC.Orange);
            UIB.At(bar.GetComponent<RectTransform>(), 0.5f, 1f, 0, -270, 600, 44);
            bar.Value = r.progress;

            float y = -360f;
            var again = GlossyButton.Create(card, "Again", BtnColor.Green, "oops.try_again", 700, 190, UIType.Button, "retry", () => { ui.RetryLevel(); }, false);
            UIB.At(again.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 700, 190);
            again.Pulse = true;
            y -= 220f;

            bool canContinue = Services.Flow != null && Services.Flow.CanContinueThisRun && Services.Ads != null;
            if (canContinue)
            {
                var cont = GlossyButton.Create(card, "Continue", BtnColor.Blue, "oops.continue_ad", 700, 130, UIType.ButtonSmall, "ad", DoContinue, false);
                UIB.At(cont.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 700, 130);
                y -= 160f;
            }

            bool help = ServicesExt.Progress != null && ServicesExt.Progress.ShouldOfferHelp(r.levelIndex) && Services.Ads != null;
            if (help)
            {
                var hb = GlossyButton.Create(card, "Shield", BtnColor.Purple, "oops.help_shield", 700, 120, UIType.ButtonSmall, "ad", DoShield, false);
                UIB.At(hb.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 700, 120);
                y -= 150f;
            }

            var home = GlossyButton.Create(card, "Home", BtnColor.Gray, "pause.home", 700, 120, UIType.ButtonSmall, "home", () => { ui.GoHome(null); }, false);
            UIB.At(home.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 700, 120);
            y -= 120f;
        }

        void DoContinue()
        {
            var u = ui;
            Services.Ads.ShowRewarded("continue", ok =>
            {
                if (!ok) return;
                u.CloseAllPopups();
                if (Services.Flow != null) Services.Flow.ContinueAfterRewardedAd();
            });
        }

        void DoShield()
        {
            var u = ui;
            Services.Ads.ShowRewarded("free_shield", ok =>
            {
                if (!ok) return;
                WhiskerSlope.Gameplay.GameFlow.StartWithShield = true;
                u.RetryLevel();
            });
        }
    }

    public class CompletePopup : PopupBase
    {
        LevelResult r;
        bool applied;
        int reward;
        LocText rewardText;
        GlossyButton doubleBtn;
        Image[] stars = new Image[3];

        protected override Vector2 CardSize { get { return new Vector2(940, 1060); } }
        bool leaving;

        protected override void Build(RectTransform card)
        {
            if (Data is LevelResult) r = (LevelResult)Data;
            reward = r.baseReward + r.coinsCollected;
            var title = UIB.Banner(card, "Title", "complete.title", 860, 130, UIC.Green, UIType.H2);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 65, 860, 130);

            for (int i = 0; i < 3; i++)
            {
                float sz = (i == 1) ? 230f : 180f;
                var st = UIB.Img(card, "Star" + i, UISprites.Star(i < r.stars), Color.white, false);
                UIB.At(st.rectTransform, 0.5f, 1f, (i - 1) * 230f, (i == 1) ? -90f : -120f, sz, sz);
                st.rectTransform.pivot = new Vector2(0.5f, 1f);
                st.rectTransform.localScale = Vector3.zero;
                stars[i] = st;
            }

            // reward row: coin icon on the left, amount to its right with a clear gap
            var row = UIB.Rect("RewardRow", card);
            UIB.At(row, 0.5f, 1f, 0, -350, 560, 110);
            var coin = UIIcons.Make("coin", row, 100);
            UIB.At(coin, 0f, 0.5f, 10, 0, 100, 100);
            rewardText = UIB.LText(row, "Reward", "complete.reward", UIType.H1, UIC.Gold, TextAnchor.MiddleLeft, true, reward);
            UIB.At(rewardText.GetComponent<RectTransform>(), 0f, 0.5f, 140, 0, 410, 110);

            if (r.airBonus > 0)
            {
                var air = UIB.LText(card, "Air", "complete.air", UIType.Body, Color.white, TextAnchor.MiddleCenter, true, r.airBonus);
                UIB.At(air.GetComponent<RectTransform>(), 0.5f, 1f, 0, -470, 800, 64);
            }
            var next = GlossyButton.Create(card, "Next", BtnColor.Green, "complete.next", 700, 140, UIType.Button, null, DoNext, false);
            UIB.At(next.GetComponent<RectTransform>(), 0.5f, 1f, 0, -565, 700, 140);
            next.Pulse = true;

            doubleBtn = GlossyButton.Create(card, "Double", BtnColor.Purple, "complete.double", 700, 120, UIType.ButtonSmall, null, DoDouble, false);
            UIB.At(doubleBtn.GetComponent<RectTransform>(), 0.5f, 1f, 0, -740, 700, 120);
            if (Services.Ads == null || ServicesExt.Progress == null) doubleBtn.gameObject.SetActive(false);

            var home = GlossyButton.Create(card, "Home", BtnColor.Blue, "complete.home", 700, 120, UIType.ButtonSmall, null, DoHome, false);
            UIB.At(home.GetComponent<RectTransform>(), 0.5f, 1f, 0, -890, 700, 120);

            StartCoroutine(AnimStars());
            StartCoroutine(CountUp());
        }

        IEnumerator AnimStars()
        {
            for (int i = 0; i < 3; i++)
            {
                if (stars[i] == null) yield break;
                yield return new WaitForSecondsRealtime(0.3f);
                if (stars[i] == null) yield break;
                bool earned = i < r.stars;
                if (earned) Sfx.Play("star");
                float t = 0f;
                while (t < 1f)
                {
                    if (stars[i] == null) yield break;
                    t += Time.unscaledDeltaTime / 0.3f;
                    float k = Mathf.Clamp01(t);
                    float s = earned ? Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)) : k * 0.9f;
                    stars[i].rectTransform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
            }
        }

        IEnumerator CountUp()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            float t = 0f; int shown = 0;
            while (t < 1f && rewardText != null)
            {
                t += Time.unscaledDeltaTime / 0.9f;
                int v = Mathf.RoundToInt(Mathf.Lerp(0, reward, Mathf.Clamp01(t)));
                if (v != shown) { shown = v; rewardText.SetKey("complete.reward", v); if (v % 3 == 0) Sfx.Play("click"); }
                yield return null;
            }
            if (rewardText != null) { rewardText.SetKey("complete.reward", reward); Sfx.Play("reward"); }
        }

        void Apply(bool doubled)
        {
            if (applied) return;
            applied = true;
            if (ServicesExt.Progress != null) ServicesExt.Progress.ApplyResult(r, doubled);
        }

        void DoDouble()
        {
            if (applied || Services.Ads == null) return;
            doubleBtn.Interactable = false;
            Services.Ads.ShowRewarded("double_coins", ok =>
            {
                if (this == null) return;
                if (ok)
                {
                    Apply(true);
                    reward = (r.baseReward + r.coinsCollected) * 2;
                    rewardText.SetKey("complete.reward", reward);
                    doubleBtn.gameObject.SetActive(false);
                }
                else if (!applied) doubleBtn.Interactable = true;
            });
        }

        void DoHome()
        {
            if (leaving) return;
            leaving = true;
            Apply(false);
            ui.GoHome(null);
        }

        public override void OnBack() { DoHome(); }

        void DoNext()
        {
            if (leaving) return;
            leaving = true;
            Apply(false);
            var u = ui;
            int next = r.levelIndex + 1;
            bool last = next >= UIData.LevelCount;
            // the popup stays up until the screen fade hides it (no bare HUD flash)
            Action go = () =>
            {
                if (last) u.GoHome(() => u.Show<MapScreen>());
                else u.BeginLevel(next);
            };
            if (Services.Ads != null) Services.Ads.MaybeShowInterstitial("level_end", go);
            else go();
        }
    }
}
