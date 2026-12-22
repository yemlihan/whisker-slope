// Whisker Slope - Map, Intro overlay and HUD screens.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class MapScreen : ScreenBase
    {
        ScrollRect scroll;
        RectTransform content;
        const float NodeSize = 150f, Step = 230f, Pad = 160f;
        float contentH;
        readonly List<GameObject> built = new List<GameObject>();

        protected override void Build()
        {
            UIB.GradientBg(Rt, new Color(0.62f, 0.85f, 1f, 1f), new Color(0.92f, 0.97f, 1f, 1f), 0.94f);

            scroll = UIB.Scroll(Safe, "Scroll", true);
            var srt = scroll.GetComponent<RectTransform>();
            UIB.Stretch(srt);
            srt.offsetMin = new Vector2(0, 250);
            srt.offsetMax = new Vector2(0, -230);
            content = scroll.content;

            var head = UIB.Banner(Safe, "Header", null, 700, 170, UIC.Orange, 60);
            UIB.At(head.rectTransform, 0.5f, 1f, 0, -30, 700, 170);
            var w = UIB.LText(head.transform, "World", "map.world", 60, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(w.GetComponent<RectTransform>(), 0.5f, 1f, 0, -14, 640, 76);
            var c = UIB.LText(head.transform, "City", "map.city", 56, UIC.Gold, TextAnchor.MiddleCenter, true);
            UIB.At(c.GetComponent<RectTransform>(), 0.5f, 0f, 0, 12, 640, 70);

            var back = GlossyButton.Create(Safe, "Back", BtnColor.Blue, null, 120, 120, 40, "back", () => ui.Show<HomeScreen>(), false);
            UIB.At(back.GetComponent<RectTransform>(), 0f, 1f, 20, -30, 120, 120);
            UIB.MirrorIfRtl(back.GetComponent<RectTransform>());

            var go = GlossyButton.Create(Safe, "Go", BtnColor.Green, "map.go", 620, 190, 90, "play", () => ui.BeginLevel(UIData.Highest), false);
            UIB.At(go.GetComponent<RectTransform>(), 0.5f, 0f, 0, 30, 620, 190);
            go.Pulse = true;
        }

        public override void OnShow() { Refresh(); StartCoroutine(ScrollToCurrent()); }

        public override void OnBack() { ui.Show<HomeScreen>(); }

        float NodeY(int i) { return Pad + i * Step; }                       // from bottom of content
        float NodeX(int i) { return Mathf.Sin(i * 0.95f) * 300f; }

        public override void Refresh()
        {
            if (content == null) return;
            for (int i = 0; i < built.Count; i++) if (built[i] != null) Destroy(built[i]);
            built.Clear();
            int count = UIData.LevelCount;
            int highest = UIData.Highest;
            contentH = Pad * 2f + (count - 1) * Step;
            content.sizeDelta = new Vector2(0, contentH);

            // dotted path
            for (int i = 0; i < count - 1; i++)
            {
                for (int k = 1; k <= 3; k++)
                {
                    float f = k / 4f;
                    float x = Mathf.Lerp(NodeX(i), NodeX(i + 1), f);
                    float y = Mathf.Lerp(NodeY(i), NodeY(i + 1), f);
                    var d = UIB.Img(content, "dot", UISprites.FlatCircle(i < highest ? UIC.Gold : UIC.Gray), Color.white, false);
                    UIB.At(d.rectTransform, 0.5f, 1f, x, -(contentH - y), 30, 30);
                    d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    built.Add(d.gameObject);
                }
            }
            for (int i = 0; i < count; i++) MakeNode(i, highest);
        }

        void MakeNode(int i, int highest)
        {
            int stars = UIData.Stars(i);
            bool unlocked = i <= highest;
            bool done = unlocked && stars > 0;
            bool cur = (i == highest) && !done;
            BtnColor col = done ? BtnColor.Gold : (cur ? BtnColor.Green : BtnColor.Gray);
            float size = cur ? NodeSize * 1.15f : NodeSize;
            var img = UIB.Img(content, "Node" + i, UISprites.RoundButton(col), Color.white, true);
            UIB.At(img.rectTransform, 0.5f, 1f, NodeX(i), -(contentH - NodeY(i)), size, size);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var sd = img.gameObject.AddComponent<Shadow>();
            sd.effectColor = new Color(0, 0, 0, 0.3f);
            sd.effectDistance = new Vector2(0, -8);
            int idx = i;
            var btn = GlossyButton.Attach(img, () =>
            {
                if (idx <= UIData.Highest) ui.BeginLevel(idx);
                else ui.Toast(Services.T("generic.locked"));
            });
            btn.Pulse = cur;
            built.Add(img.gameObject);

            if (unlocked)
            {
                var t = UIB.Txt(img.transform, "Num", (i + 1).ToString(), (int)(size * 0.5f), Color.white, TextAnchor.MiddleCenter, true);
                UIB.Stretch(t.rectTransform);
            }
            else
            {
                var l = UIIcons.Make("lock", img.transform, size * 0.6f);
                UIB.At(l, 0.5f, 0.5f, 0, 0, size * 0.6f, size * 0.6f);
            }
            if (done)
            {
                for (int s = 0; s < 3; s++)
                {
                    var st = UIB.Img(img.transform, "Star" + s, UISprites.Star(s < stars), Color.white, false);
                    float sz = size * 0.36f;
                    UIB.At(st.rectTransform, 0.5f, 0f, (s - 1) * sz * 0.9f, -sz * 0.55f + (s == 1 ? -4 : 6), sz, sz);
                }
            }
        }

        IEnumerator ScrollToCurrent()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            float vh = scroll.viewport.rect.height;
            float fromTop = contentH - NodeY(UIData.Highest);
            float y = Mathf.Clamp(fromTop - vh * 0.5f, 0f, Mathf.Max(0f, contentH - vh));
            content.anchoredPosition = new Vector2(0, y);
        }
    }

    public class IntroOverlay : ScreenBase
    {
        float timeout;

        protected override void Build()
        {
            var skip = GlossyButton.Create(Safe, "Skip", BtnColor.Blue, "intro.skip", 260, 100, 44, null, () =>
            {
                if (Services.Flow != null) Services.Flow.SkipIntro();
            }, false);
            UIB.At(skip.GetComponent<RectTransform>(), 1f, 1f, -24, -24, 260, 100);
            UIB.MirrorIfRtl(skip.GetComponent<RectTransform>());

            var tap = UIB.Img(Safe, "TapHint", UISprites.Pill(null, new Color(0.1f, 0.2f, 0.38f, 0.92f), new Color(0.08f, 0.15f, 0.3f, 0.92f), UIC.Navy), Color.white, false);
            UIB.At(tap.rectTransform, 0.5f, 0.22f, 0, 0, 820, 130);
            var tt = UIB.LText(tap.transform, "Txt", "intro.tap", 56, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(tt.GetComponent<RectTransform>());
            tapHint = tap.rectTransform;
        }

        RectTransform tapHint;

        public override void OnShow() { timeout = 0f; }

        void Update()
        {
            timeout += Time.unscaledDeltaTime;
            if (tapHint != null) tapHint.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(timeout * 5f));
            if (Services.Flow == null || Services.Flow.IsPlaying) ui.Show<HudScreen>();
        }
    }

    public class HudScreen : ScreenBase
    {
        Text coinText;
        CounterPill coinPill;
        ProgressBar bar;
        RectTransform paw;
        LocText speedText, levelText, hintText;
        GameObject hintRoot;
        Image turboFill, turboGlow;
        GlossyButton turboBtn;
        bool turboActive;
        float charge, glowT, hintTimer;
        int lastKmh = -1;
        int level;
        readonly List<string> hints = new List<string>();
        int hintIndex;
        string guideKey;          // contextual guide (levels 1-2) that overrides the rotating hints
        float guideT;
        float lastProgress;

        protected override void Build()
        {
            coinPill = CounterPill.Create(Safe, "Coins", "coin", 300, 90, false);
            UIB.At(coinPill.GetComponent<RectTransform>(), 0f, 1f, 16, -16, 300, 90);
            UIB.MirrorIfRtl(coinPill.GetComponent<RectTransform>());

            var pause = GlossyButton.Create(Safe, "Pause", BtnColor.Blue, null, 100, 100, 40, "pause", OnPause, false);
            UIB.At(pause.GetComponent<RectTransform>(), 1f, 1f, -16, -12, 100, 100);
            UIB.MirrorIfRtl(pause.GetComponent<RectTransform>());

            levelText = UIB.LText(Safe, "Level", "home.level", 46, Color.white, TextAnchor.MiddleCenter, true, 1);
            UIB.At(levelText.GetComponent<RectTransform>(), 0.5f, 1f, 0, -22, 360, 70);

            bar = ProgressBar.Create(Safe, "Progress", 760, 44, UIC.Green);
            UIB.At(bar.GetComponent<RectTransform>(), 0.5f, 1f, 0, -150, 760, 44);
            var flag = UIIcons.Make("flag", bar.transform, 90);
            UIB.At(flag, 1f, 0.5f, 30, 14, 90, 90);
            var pawBg = UIB.Img(bar.transform, "Paw", UISprites.RoundButton(BtnColor.Orange), Color.white, false);
            paw = pawBg.rectTransform;
            paw.anchorMin = new Vector2(0, 0.5f);
            paw.anchorMax = new Vector2(0, 0.5f);
            paw.pivot = new Vector2(0.5f, 0.5f);
            paw.sizeDelta = new Vector2(80, 80);
            var pi = UIIcons.Make("paw", paw, 48);
            UIB.At(pi, 0.5f, 0.5f, 0, 0, 48, 48);

            var sp = UIB.Img(Safe, "Speed", UISprites.Pill(null, UIC.Dark, UIC.Shade(UIC.Dark, 0.7f), UIC.Navy), Color.white, false);
            UIB.At(sp.rectTransform, 0.5f, 1f, 0, -230, 280, 68);
            speedText = UIB.LText(sp.transform, "Txt", "hud.kmh", 38, Color.white, TextAnchor.MiddleCenter, true, 0);
            UIB.Stretch(speedText.GetComponent<RectTransform>());

            // turbo (right side, kept off the bottom corners)
            turboGlow = UIB.Img(Safe, "TurboGlow", UISprites.WhiteCircle(), new Color(1f, 0.85f, 0.2f, 0f), false);
            UIB.At(turboGlow.rectTransform, 1f, 0.22f, -4, 0, 240, 240);
            var ring = UIB.Img(Safe, "TurboRing", UISprites.Circle(null, UIC.Dark, UIC.Shade(UIC.Dark, 0.6f), UIC.Navy), Color.white, false);
            UIB.At(ring.rectTransform, 1f, 0.22f, -24, 0, 190, 190);
            turboFill = UIB.Img(ring.transform, "Fill", UISprites.Circle(null, UIC.Lighten(UIC.Gold, 0.3f), UIC.Gold, UIC.Gold), Color.white, false);
            UIB.Stretch(turboFill.rectTransform);
            turboFill.rectTransform.offsetMin = new Vector2(10, 10);
            turboFill.rectTransform.offsetMax = new Vector2(-10, -10);
            turboFill.type = Image.Type.Filled;
            turboFill.fillMethod = Image.FillMethod.Radial360;
            turboFill.fillOrigin = (int)Image.Origin360.Top;
            turboFill.fillClockwise = true;
            turboFill.fillAmount = 0f;
            var tb = GlossyButton.Create(ring.transform, "TurboBtn", BtnColor.Orange, "hud.turbo", 140, 140, 30, "bolt", OnTurbo, true);
            var trt = tb.GetComponent<RectTransform>();
            UIB.At(trt, 0.5f, 0.5f, 0, 0, 140, 140);
            tb.SetSprite(UISprites.RoundButton(BtnColor.Orange));
            Sprite turboArt = Resources.Load<Sprite>("UI/round_turbo");
            if (turboArt != null)
            {
                // art already shows the flame: drop the bolt icon and the text label
                tb.SetSprite(turboArt);
                tb.Bg.type = Image.Type.Simple;
                Transform boltIc = trt.Find("icon_bolt");
                if (boltIc != null) boltIc.gameObject.SetActive(false);
                if (tb.Label != null) tb.Label.gameObject.SetActive(false);
            }
            turboBtn = tb;
            UIB.MirrorIfRtl(ring.rectTransform);
            UIB.MirrorIfRtl(turboGlow.rectTransform);

            // tutorial hint
            var hint = UIB.Img(Safe, "Hint", UISprites.Pill(null, new Color(0.1f, 0.2f, 0.38f, 0.92f), new Color(0.08f, 0.15f, 0.3f, 0.92f), UIC.Navy), Color.white, false);
            UIB.At(hint.rectTransform, 0.5f, 0.80f, 0, 0, 860, 110);
            hintText = UIB.LText(hint.transform, "Txt", "tutorial.swipe_sides", 40, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(hintText.GetComponent<RectTransform>());
            hintText.GetComponent<RectTransform>().offsetMin = new Vector2(30, 10);
            hintText.GetComponent<RectTransform>().offsetMax = new Vector2(-30, -10);
            hintRoot = hint.gameObject;
            hintRoot.SetActive(false);

            GameEvents.CoinCollected += OnCoins;
            GameEvents.ProgressChanged += OnProgress;
            GameEvents.TurboChargeChanged += OnCharge;
            GameEvents.TurboActiveChanged += OnTurboActive;
            GameEvents.SpeedChanged += OnSpeed;
            GameEvents.LevelStarted += OnLevelStarted;
        }

        protected override void OnDestroy()
        {
            GameEvents.CoinCollected -= OnCoins;
            GameEvents.ProgressChanged -= OnProgress;
            GameEvents.TurboChargeChanged -= OnCharge;
            GameEvents.TurboActiveChanged -= OnTurboActive;
            GameEvents.SpeedChanged -= OnSpeed;
            GameEvents.LevelStarted -= OnLevelStarted;
            base.OnDestroy();
        }

        public override void OnBack() { OnPause(); }

        void OnPause()
        {
            if (ui.HasPopup<PausePopup>()) return;
            if (Services.Flow != null) Services.Flow.Pause();
            ui.OpenPopup<PausePopup>();
        }

        void OnTurbo() { if (Services.Flow != null) Services.Flow.ActivateTurbo(); }

        void OnLevelStarted(int i)
        {
            level = i;
            coinPill.SetValue(0);
            bar.Value = 0f;
            SetPaw(0f);
            charge = 0f;
            turboFill.fillAmount = 0f;
            turboActive = false;
            lastKmh = -1;
            levelText.SetKey("home.level", i + 1);
            hints.Clear();
            hintIndex = 0;
            hintTimer = 0f;
            guideKey = null; guideT = 0f; lastProgress = 0f;
            if (i == 0) { hints.Add("tutorial.swipe_sides"); hints.Add("tutorial.ramp"); }
            else if (i == 1) { hints.Add("tutorial.ramp"); hints.Add("tutorial.turbo"); }
            else if (i == 2) { hints.Add("tutorial.swipe_sides"); hints.Add("tutorial.turbo"); }
            ShowHint();
        }

        void ShowHint()
        {
            if (hintIndex < hints.Count)
            {
                hintText.SetKey(hints[hintIndex]);
                hintRoot.SetActive(true);
            }
            else hintRoot.SetActive(false);
        }

        void OnCoins(int total) { coinPill.SetValue(total); }
        void OnProgress(float p)
        {
            bar.Value = p; SetPaw(p);
            lastProgress = p;
            if (level > 1 || guideT > 0f) return;           // guide only on the first two levels
            WhiskerSlope.Gameplay.LevelData lv = WhiskerSlope.Gameplay.LevelCatalog.Get(level);
            float z = p * lv.FinishZ;
            for (int c = 0; c < lv.chunks.Length; c++)
            {
                if (lv.chunks[c] != WhiskerSlope.Gameplay.ChunkPattern.RampWithCoins && lv.chunks[c] != WhiskerSlope.Gameplay.ChunkPattern.RampAtEnd) continue;
                float rz = c * WhiskerSlope.Track.ChunkLayout.ChunkLen + (lv.chunks[c] == WhiskerSlope.Gameplay.ChunkPattern.RampAtEnd ? 19f : 6f);
                float d = rz - z;
                if (d > 0f && d < 60f) { SetGuide("tutorial.ramp_ahead", 2.4f); break; }
                if (d >= 60f) break;
            }
        }

        void SetGuide(string key, float seconds)
        {
            guideKey = key; guideT = seconds;
            hintText.SetKey(key);
            hintRoot.SetActive(true);
        }
        void OnCharge(float c) { charge = Mathf.Clamp01(c); turboFill.fillAmount = charge; }
        void OnTurboActive(bool a) { turboActive = a; }
        void OnSpeed(float kmh)
        {
            int k = Mathf.RoundToInt(kmh);
            if (k == lastKmh) return;
            int prevKmh = lastKmh;
            lastKmh = k;
            speedText.SetKey("hud.kmh", k);
            if (level <= 1 && prevKmh >= 0)
            {
                if (k - prevKmh >= 18) SetGuide("tutorial.ramp_good", 3f);                              // just hit a ramp
                else if (k < 45 && lastProgress > 0.04f && guideT <= 0f) SetGuide("tutorial.low_speed", 3f);  // running out of speed
            }
        }

        void SetPaw(float p)
        {
            float w = ((RectTransform)bar.transform).rect.width;
            if (w <= 1f) w = 760f;
            paw.anchoredPosition = new Vector2(Mathf.Lerp(30f, w - 30f, Mathf.Clamp01(p)), 0);
        }

        public override void OnShow()
        {
            SetPaw(bar.Value);
            hintTimer = 0f;
            ShowHint();
        }

        void Update()
        {
            glowT += Time.unscaledDeltaTime;
            float a = 0f;
            if (turboActive) a = 0.55f + 0.3f * Mathf.Sin(glowT * 10f);
            else if (charge >= 0.999f) a = 0.25f + 0.2f * Mathf.Sin(glowT * 6f);
            var gc = turboGlow.color;
            gc.a = a;
            turboGlow.color = gc;
            turboBtn.Pulse = (charge >= 0.999f && !turboActive);

            if (guideT > 0f)
            {
                guideT -= Time.unscaledDeltaTime;
                if (guideT <= 0f) { guideKey = null; hintTimer = 0f; ShowHint(); }
                return;
            }
            if (hintRoot.activeSelf)
            {
                hintTimer += Time.unscaledDeltaTime;
                if (hintTimer >= 3f)
                {
                    hintTimer = 0f;
                    hintIndex++;
                    ShowHint();
                }
            }
        }
    }
}
