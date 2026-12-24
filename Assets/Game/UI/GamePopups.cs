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
        protected override Vector2 CardSize { get { return new Vector2(780, 600); } }

        protected override void Build(RectTransform card)
        {
            var title = UIB.Banner(card, "Title", "pause.title", 460, 110, UIC.Blue, UIType.H2);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 460, 110);

            var resume = GlossyButton.Create(card, "Resume", BtnColor.Green, "pause.resume", 560, 140, UIType.Button, null, DoResume, false);
            UIB.At(resume.GetComponent<RectTransform>(), 0.5f, 1f, 0, -110, 560, 140);
            var retry = GlossyButton.Create(card, "Retry", BtnColor.Orange, "pause.retry", 560, 100, UIType.ButtonSmall, null, () => { ui.RetryLevel(); }, false);
            UIB.At(retry.GetComponent<RectTransform>(), 0.5f, 1f, 0, -275, 560, 100);
            var home = GlossyButton.Create(card, "Home", BtnColor.Blue, "pause.home", 560, 100, UIType.ButtonSmall, null, () => { ui.GoHome(null); }, false);
            UIB.At(home.GetComponent<RectTransform>(), 0.5f, 1f, 0, -400, 560, 100);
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
        protected override Vector2 CardSize { get { return new Vector2(780, OopsHeight()); } }
        bool ShowContinue { get { return Services.Flow != null && Services.Flow.CanContinueThisRun && Services.Ads != null; } }
        bool ShowHelp { get { return ServicesExt.Progress != null && Data is LevelResult && ServicesExt.Progress.ShouldOfferHelp(((LevelResult)Data).levelIndex) && Services.Ads != null; } }
        float OopsHeight()
        {
            float h = 340f + 150f + 28f + 84f + 56f;   // header + retry + gap + home + bottom pad
            if (ShowContinue) h += 92f + 22f;
            if (ShowHelp) h += 92f + 22f;
            return h;
        }
        public override void OnBack() { }

        protected override void Build(RectTransform card)
        {
            if (Data is LevelResult) r = (LevelResult)Data;
            var title = UIB.Banner(card, "Title", "oops.title", 460, 110, UIC.Red, UIType.H2);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 460, 110);

            int pct = Mathf.RoundToInt(Mathf.Clamp01(r.progress) * 100f);
            var pt = UIB.LText(card, "Pct", "oops.progress", 96, UIC.Orange, TextAnchor.MiddleCenter, true, pct);
            UIB.At(pt.GetComponent<RectTransform>(), 0.5f, 1f, 0, -105, 500, 120);
            var bar = ProgressBar.Create(card, "Bar", 520, 30, UIC.Orange);
            UIB.At(bar.GetComponent<RectTransform>(), 0.5f, 1f, 0, -235, 520, 30);
            bar.Value = r.progress;

            float y = -325f;
            var again = GlossyButton.Create(card, "Again", BtnColor.Green, "oops.try_again", 560, 150, UIType.Button, null, () => { Bank(); if (Services.Ads != null) Services.Ads.MaybeShowInterstitial("retry", ui.RetryLevel); else ui.RetryLevel(); }, false);
            UIB.At(again.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 560, 150);
            again.Pulse = true;
            y -= 150f + 28f;

            if (ShowContinue)
            {
                var cont = GlossyButton.Create(card, "Continue", BtnColor.Blue, "oops.continue_ad", 560, 92, UIType.ButtonSmall, "ad", DoContinue, false);
                UIB.At(cont.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 560, 92);
                y -= 92f + 22f;
            }

            if (ShowHelp)
            {
                var hb = GlossyButton.Create(card, "Shield", BtnColor.Purple, "oops.help_shield", 560, 92, UIType.ButtonSmall, "ad", DoShield, false);
                UIB.At(hb.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 560, 92);
                y -= 92f + 22f;
            }

            var home = GlossyButton.Create(card, "Home", BtnColor.Gray, "pause.home", 360, 84, UIType.ButtonSmall, null, () => { Bank(); ui.GoHome(null); }, false);
            UIB.At(home.GetComponent<RectTransform>(), 0.5f, 1f, 0, y, 360, 84);
        }

        bool banked;
        // coins picked up before the crash still belong to the player (retry / home / shield retry)
        void Bank()
        {
            if (banked) return;
            banked = true;
            if (ServicesExt.Progress != null) ServicesExt.Progress.ApplyResult(r, false);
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
                Bank();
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

        protected override Vector2 CardSize { get { return new Vector2(820, 900); } }
        bool leaving;

        protected override void Build(RectTransform card)
        {
            if (Data is LevelResult) r = (LevelResult)Data;
            reward = r.baseReward + r.coinsCollected;
            var title = UIB.Banner(card, "Title", "complete.title", 560, 110, UIC.Green, UIType.H2);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 560, 110);

            for (int i = 0; i < 3; i++)
            {
                float sz = (i == 1) ? 190f : 150f;
                var st = UIB.Img(card, "Star" + i, UISprites.Star(i < r.stars), Color.white, false);
                UIB.At(st.rectTransform, 0.5f, 1f, (i - 1) * 190f, (i == 1) ? -80f : -105f, sz, sz);
                st.rectTransform.pivot = new Vector2(0.5f, 1f);
                st.rectTransform.localScale = Vector3.zero;
                stars[i] = st;
            }

            // reward row: coin icon on the left, amount to its right with a clear gap
            var row = UIB.Rect("RewardRow", card);
            UIB.At(row, 0.5f, 1f, 0, -300, 560, 100);
            var coin = UIIcons.Make("coin", row, 100);
            UIB.At(coin, 0f, 0.5f, 10, 0, 100, 100);
            rewardText = UIB.LText(row, "Reward", "complete.reward", UIType.H1, UIC.Gold, TextAnchor.MiddleLeft, true, reward);
            UIB.At(rewardText.GetComponent<RectTransform>(), 0f, 0.5f, 140, 0, 410, 110);

            if (r.airBonus > 0)
            {
                var air = UIB.LText(card, "Air", "complete.air", UIType.Body, Color.white, TextAnchor.MiddleCenter, true, r.airBonus);
                UIB.At(air.GetComponent<RectTransform>(), 0.5f, 1f, 0, -405, 700, 56);
            }
            var next = GlossyButton.Create(card, "Next", BtnColor.Green, "complete.next", 600, 130, UIType.Button, null, DoNext, false);
            UIB.At(next.GetComponent<RectTransform>(), 0.5f, 1f, 0, -480, 600, 130);
            next.Pulse = true;

            doubleBtn = GlossyButton.Create(card, "Double", BtnColor.Purple, "complete.double", 600, 92, UIType.ButtonSmall, null, DoDouble, false);
            UIB.At(doubleBtn.GetComponent<RectTransform>(), 0.5f, 1f, 0, -640, 600, 92);
            if (Services.Ads == null || ServicesExt.Progress == null) doubleBtn.gameObject.SetActive(false);

            var home = GlossyButton.Create(card, "Home", BtnColor.Blue, "complete.home", 360, 84, UIType.ButtonSmall, null, DoHome, false);
            UIB.At(home.GetComponent<RectTransform>(), 0.5f, 1f, 0, -760, 360, 84);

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
