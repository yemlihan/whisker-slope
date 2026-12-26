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
        Text worldTxt, nameTxt;
        Image bg;
        const float NodeSize = 150f, Step = 230f, Pad = 160f;
        float contentH;
        readonly List<GameObject> built = new List<GameObject>();

        // sky colours per world: city sunset, summer mountain, snow mountain, bathroom / sea
        static readonly Color[] SkyTop = { new Color(0.78f, 0.66f, 0.88f), new Color(0.55f, 0.82f, 0.98f), new Color(0.70f, 0.84f, 0.98f), new Color(0.50f, 0.85f, 0.88f) };
        static readonly Color[] SkyBot = { new Color(1f, 0.86f, 0.74f), new Color(0.80f, 0.95f, 0.70f), new Color(0.95f, 0.98f, 1f), new Color(0.96f, 0.93f, 0.80f) };

        protected override void Build()
        {
            bg = UIB.GradientBg(Rt, SkyTop[1], SkyBot[1], 1f);

            scroll = UIB.Scroll(Safe, "Scroll", true);
            var srt = scroll.GetComponent<RectTransform>();
            UIB.Stretch(srt);
            srt.offsetMin = new Vector2(0, 250);
            srt.offsetMax = new Vector2(0, -230);
            content = scroll.content;

            // wooden-orange ribbon like the reference art
            var head = UIB.Img(Safe, "Header", UISprites.Pill(null, new Color(1f, 0.72f, 0.25f, 1f), new Color(0.93f, 0.50f, 0.12f, 1f), new Color(0.55f, 0.28f, 0.08f, 1f)), Color.white, false);
            UIB.At(head.rectTransform, 0.5f, 1f, 0, -30, 620, 150);
            worldTxt = UIB.Txt(head.transform, "World", "", UIType.Label, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(worldTxt.rectTransform, 0.5f, 1f, 0, -14, 560, 44);
            nameTxt = UIB.Txt(head.transform, "City", "", UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(nameTxt.rectTransform, 0.5f, 0f, 0, 12, 560, 80);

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
        Vector2 P(int i) { return new Vector2(NodeX(i), -(contentH - NodeY(i))); }

        void SetWorld(int w)
        {
            w = Mathf.Clamp(w, 0, 3);
            int a = WhiskerSlope.Gameplay.LevelCatalog.World(w * 10);      // art / colour id of this world (first world = summer mountain)
            bg.sprite = UISprites.Gradient(SkyTop[a], SkyBot[a]);
            worldTxt.text = Services.T("map.world").Replace("1", (w + 1).ToString());
            nameTxt.text = Services.T("map.w" + a);
        }

        /// A thick road segment between two points (content space, anchored top-centre).
        void Road(Vector2 a, Vector2 b, float width, Sprite spr, Color col)
        {
            var im = UIB.Img(content, "road", spr, col, false);
            var rt = im.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Vector2 d = b - a;
            rt.sizeDelta = new Vector2(d.magnitude + width * 0.9f, width);
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            im.raycastTarget = false;
            built.Add(im.gameObject);
        }

        public override void Refresh()
        {
            if (content == null) return;
            for (int i = 0; i < built.Count; i++) if (built[i] != null) Destroy(built[i]);
            built.Clear();
            int count = UIData.LevelCount;
            int highest = UIData.Highest;
            contentH = Pad * 2f + (count - 1) * Step;
            content.sizeDelta = new Vector2(0, contentH);
            SetWorld(highest / 10);

            // snowy road: gold edge, white body, blue ice lane, dashed centre line
            Sprite edge = UISprites.Soft("map_edge", 40, new Color(0.96f, 0.76f, 0.30f), false);
            Sprite body = UISprites.Soft("map_body", 40, new Color(0.97f, 0.98f, 1f), false);
            Sprite lane = UISprites.Soft("map_lane", 40, new Color(0.78f, 0.90f, 0.98f), false);
            const int sub = 6;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < count - 1; i++)
                    for (int k = 0; k < sub; k++)
                    {
                        Vector2 a = Vector2.Lerp(P(i), P(i + 1), (float)k / sub);
                        Vector2 b = Vector2.Lerp(P(i), P(i + 1), (k + 1f) / sub);
                        // smooth the zigzag with a sine bend so the road curves
                        float ta = (float)k / sub, tb = (k + 1f) / sub;
                        a.x = Mathf.Lerp(NodeX(i), NodeX(i + 1), Mathf.SmoothStep(0, 1, ta));
                        b.x = Mathf.Lerp(NodeX(i), NodeX(i + 1), Mathf.SmoothStep(0, 1, tb));
                        if (pass == 0) Road(a, b, 190f, edge, Color.white);
                        else if (pass == 1) Road(a, b, 168f, body, Color.white);
                        else if (i < highest) Road(a, b, 70f, lane, Color.white);
                    }
            // dashed centre line
            for (int i = 0; i < count - 1; i++)
                for (int k = 1; k <= 3; k++)
                {
                    float f = k / 4f;
                    float x = Mathf.Lerp(NodeX(i), NodeX(i + 1), Mathf.SmoothStep(0, 1, f));
                    float y = Mathf.Lerp(NodeY(i), NodeY(i + 1), f);
                    var d = UIB.Img(content, "dot", UISprites.FlatCircle(i < highest ? UIC.Gold : new Color(0.66f, 0.76f, 0.88f)), Color.white, false);
                    UIB.At(d.rectTransform, 0.5f, 1f, x, -(contentH - y), 26, 26);
                    d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    d.raycastTarget = false;
                    built.Add(d.gameObject);
                }
            // snowy trees along the road
            for (int i = 0; i < count; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = NodeX(i) + side * (330f + 40f * Mathf.Sin(i * 2.1f));
                var tr = UIIcons.Make("snow", content, 90f);
                UIB.At(tr, 0.5f, 1f, x, -(contentH - NodeY(i) - 60f), 110, 110);
                var gr = tr.GetComponentInChildren<Graphic>(); if (gr != null) gr.raycastTarget = false;
                built.Add(tr.gameObject);
            }
            // world banners at each new world
            for (int w = 1; w * 10 < count; w++)
            {
                float y = (NodeY(w * 10 - 1) + NodeY(w * 10)) * 0.5f;
                var ban = UIB.Img(content, "WorldBanner", UISprites.Pill(null, new Color(1f, 0.72f, 0.25f, 1f), new Color(0.93f, 0.50f, 0.12f, 1f), new Color(0.55f, 0.28f, 0.08f, 1f)), Color.white, false);
                UIB.At(ban.rectTransform, 0.5f, 1f, 0, -(contentH - y), 560, 96);
                ban.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                var tt = UIB.Txt(ban.transform, "T", Services.T("map.w" + WhiskerSlope.Gameplay.LevelCatalog.World(w * 10)), UIType.Label + 6, Color.white, TextAnchor.MiddleCenter, true);
                UIB.Stretch(tt.rectTransform);
                built.Add(ban.gameObject);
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

            var card = UIB.Img(Safe, "Title", UISprites.Rounded(null, new Color(0.12f, 0.22f, 0.4f, 0.92f), new Color(0.08f, 0.15f, 0.3f, 0.92f), UIC.Navy), Color.white, false);
            UIB.At(card.rectTransform, 0.5f, 0.74f, 0, 0, 640, 190);
            var wl = UIB.LText(card.transform, "World", "map.world", UIType.Label, UIC.Gold, TextAnchor.MiddleCenter, false);
            UIB.At(wl.GetComponent<RectTransform>(), 0.5f, 1f, 0, -14, 580, 44);
            lvl = UIB.LText(card.transform, "Level", "home.level", UIType.H1, Color.white, TextAnchor.MiddleCenter, true, 1);
            UIB.At(lvl.GetComponent<RectTransform>(), 0.5f, 0.5f, 0, -10, 580, 90);
            var cl = UIB.LText(card.transform, "City", "map.city", UIType.Small, new Color(0.8f, 0.88f, 1f, 1f), TextAnchor.MiddleCenter, false);
            UIB.At(cl.GetComponent<RectTransform>(), 0.5f, 0f, 0, 10, 580, 36);
        }

        RectTransform tapHint;
        LocText lvl;

        public override void OnShow()
        {
            timeout = 0f;
            if (lvl != null) lvl.SetKey("home.level", (ui != null ? ui.CurrentLevel : 0) + 1);
        }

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
        float lastProgress, finishZ = 1f;
        Text distText, airText;
        RectTransform bestMark, bestLabel;
        Image speedFill;
        GameObject questToast;
        Text questToastText;
        float questToastT;

        protected override void Build()
        {
            coinPill = CounterPill.Create(Safe, "Coins", "coin", 300, 90, false);
            UIB.At(coinPill.GetComponent<RectTransform>(), 0f, 1f, 16, -16, 300, 90);
            UIB.MirrorIfRtl(coinPill.GetComponent<RectTransform>());

            var pause = GlossyButton.Create(Safe, "Pause", BtnColor.Blue, null, 100, 100, 40, "pause", OnPause, false);
            UIB.At(pause.GetComponent<RectTransform>(), 1f, 1f, -16, -12, 100, 100);
            UIB.MirrorIfRtl(pause.GetComponent<RectTransform>());

            // compact info panel (top centre): level caption + distance, one rounded dark card
            var info = UIB.Img(Safe, "Info", UISprites.Rounded(null, new Color(0.12f, 0.22f, 0.4f, 0.88f), new Color(0.08f, 0.15f, 0.3f, 0.88f), UIC.Navy), Color.white, false);
            UIB.At(info.rectTransform, 0.5f, 1f, 0, -16, 340, 126);
            levelText = UIB.LText(info.transform, "Level", "home.level", UIType.Small, UIC.Gold, TextAnchor.MiddleCenter, false, 1);
            UIB.At(levelText.GetComponent<RectTransform>(), 0.5f, 1f, 0, -10, 300, 34);
            distText = UIB.Txt(info.transform, "Dist", "0m", UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(distText.rectTransform, 0.5f, 0f, 0, 8, 300, 80);

            // vertical progress bar on the right edge (a horizontal bar turned 90 degrees; 0% bottom, 100% top)
            bar = ProgressBar.Create(Safe, "Progress", 700, 44, UIC.Green);
            var brt = bar.GetComponent<RectTransform>();
            UIB.At(brt, 1f, 0.5f, -60, 40, 700, 44);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(-60f - 22f, 40f);
            brt.localRotation = Quaternion.Euler(0, 0, 90);
            var flag = UIIcons.Make("flag", bar.transform, 90);
            UIB.At(flag, 1f, 0.5f, 56, 0, 90, 90);
            flag.pivot = new Vector2(0.5f, 0.5f);
            flag.localRotation = Quaternion.Euler(0, 0, -90);
            var bm = UIB.Img(bar.transform, "Best", UISprites.Solid(), new Color(1f, 1f, 1f, 0.95f), false);
            bestMark = bm.rectTransform;
            bestMark.anchorMin = new Vector2(0, 0.5f); bestMark.anchorMax = new Vector2(0, 0.5f);
            bestMark.sizeDelta = new Vector2(6, 90);
            // child of the mark (which sits in the rotated bar): follows it exactly, shows/hides with it, counter-rotated to stay upright
            bestLabel = UIB.LText(bestMark, "BestT", "hud.best", 28, Color.white, TextAnchor.MiddleRight, true).GetComponent<RectTransform>();
            bestLabel.anchorMin = bestLabel.anchorMax = bestLabel.pivot = new Vector2(0.5f, 0.5f);
            bestLabel.sizeDelta = new Vector2(150, 40);
            bestLabel.localRotation = Quaternion.Euler(0, 0, -90);
            bestLabel.anchoredPosition = new Vector2(0f, 135f);   // local +y of the rotated bar = screen left
            var pawBg = UIB.Img(bar.transform, "Paw", UISprites.RoundButton(BtnColor.Orange), Color.white, false);
            paw = pawBg.rectTransform;
            paw.anchorMin = new Vector2(0, 0.5f);
            paw.anchorMax = new Vector2(0, 0.5f);
            paw.pivot = new Vector2(0.5f, 0.5f);
            paw.sizeDelta = new Vector2(80, 80);
            var pi = UIIcons.Make("paw", paw, 48);
            UIB.At(pi, 0.5f, 0.5f, 0, 0, 48, 48);
            paw.localRotation = Quaternion.Euler(0, 0, -90);

            airText = UIB.Txt(Safe, "Air", "", UIType.H2, UIC.Gold, TextAnchor.MiddleCenter, true);
            UIB.At(airText.rectTransform, 0.5f, 1f, 0, -160, 800, 80);
            airText.gameObject.SetActive(false);

            // speedometer ring, bottom left
            var sp = UIB.Img(Safe, "Speed", UISprites.Circle(null, UIC.Dark, UIC.Shade(UIC.Dark, 0.6f), UIC.Navy), Color.white, false);
            UIB.At(sp.rectTransform, 0f, 0f, 24, 40, 210, 210);
            UIB.MirrorIfRtl(sp.rectTransform);
            speedFill = UIB.Img(sp.transform, "Fill", UISprites.Circle(null, UIC.Lighten(UIC.Blue, 0.4f), UIC.Blue, UIC.Blue), Color.white, false);
            UIB.Stretch(speedFill.rectTransform);
            speedFill.rectTransform.offsetMin = new Vector2(8, 8); speedFill.rectTransform.offsetMax = new Vector2(-8, -8);
            speedFill.type = Image.Type.Filled; speedFill.fillMethod = Image.FillMethod.Radial360;
            speedFill.fillOrigin = (int)Image.Origin360.Bottom; speedFill.fillClockwise = true; speedFill.fillAmount = 0f;
            var inner = UIB.Img(sp.transform, "Inner", UISprites.Circle(null, UIC.Dark, UIC.Shade(UIC.Dark, 0.7f), UIC.Dark), Color.white, false);
            UIB.Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(26, 26); inner.rectTransform.offsetMax = new Vector2(-26, -26);
            speedText = UIB.LText(inner.transform, "Txt", "hud.kmh", 40, Color.white, TextAnchor.MiddleCenter, true, 0);
            UIB.Stretch(speedText.GetComponent<RectTransform>());

            // turbo (right side, kept off the bottom corners)
            turboGlow = UIB.Img(Safe, "TurboGlow", UISprites.WhiteCircle(), new Color(1f, 0.85f, 0.2f, 0f), false);
            UIB.At(turboGlow.rectTransform, 1f, 0f, -4, 15, 240, 240);
            var ring = UIB.Img(Safe, "TurboRing", UISprites.Circle(null, UIC.Dark, UIC.Shade(UIC.Dark, 0.6f), UIC.Navy), Color.white, false);
            UIB.At(ring.rectTransform, 1f, 0f, -24, 40, 190, 190);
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

            // quest-complete toast (below the distance + air texts)
            var qt = UIB.Img(Safe, "QuestToast", UISprites.Pill(null, new Color(0.2f, 0.62f, 0.3f, 0.95f), new Color(0.14f, 0.48f, 0.22f, 0.95f), UIC.Navy), Color.white, false);
            UIB.At(qt.rectTransform, 0.5f, 1f, 0, -260, 900, 100);
            questToastText = UIB.Txt(qt.transform, "Txt", "", 38, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(questToastText.rectTransform);
            questToastText.rectTransform.offsetMin = new Vector2(24, 6);
            questToastText.rectTransform.offsetMax = new Vector2(-24, -6);
            questToast = qt.gameObject;
            questToast.SetActive(false);
            WhiskerSlope.Economy.Quests.OnCompleted += OnQuestCompleted;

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
            GameEvents.AirTimeChanged += OnAir;
        }

        protected override void OnDestroy()
        {
            GameEvents.CoinCollected -= OnCoins;
            GameEvents.ProgressChanged -= OnProgress;
            GameEvents.TurboChargeChanged -= OnCharge;
            GameEvents.TurboActiveChanged -= OnTurboActive;
            GameEvents.SpeedChanged -= OnSpeed;
            GameEvents.LevelStarted -= OnLevelStarted;
            GameEvents.AirTimeChanged -= OnAir;
            WhiskerSlope.Economy.Quests.OnCompleted -= OnQuestCompleted;
            base.OnDestroy();
        }

        public override void OnBack() { OnPause(); }

        void OnPause()
        {
            if (ui.HasPopup<PausePopup>()) return;
            if (Services.Flow != null) Services.Flow.Pause();
            ui.OpenPopup<PausePopup>();
        }

        void OnQuestCompleted(int i)
        {
            if (questToast == null) return;
            questToastText.text = Services.T("quest.complete") + " " + WhiskerSlope.Economy.Quests.Describe(i);
            questToast.SetActive(true);
            questToastT = 2.5f;
            Sfx.Play("reward");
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
            finishZ = Mathf.Max(1f, WhiskerSlope.Gameplay.LevelCatalog.Get(i).FinishZ);
            distText.text = "0m";
            airText.gameObject.SetActive(false);
            float bw = ((RectTransform)bar.transform).rect.width; if (bw <= 1f) bw = 700f;
            float best = WhiskerSlope.Economy.HomeUpgrades.Best(i);
            bestMark.gameObject.SetActive(best > 0.02f && best < 0.99f);
            bestMark.anchoredPosition = new Vector2(Mathf.Lerp(30f, bw - 30f, best), 0f);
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
            if (Services.Flow != null) { level = Services.Flow.CurrentLevel; finishZ = Mathf.Max(1f, WhiskerSlope.Gameplay.LevelCatalog.Get(level).FinishZ); }   // never rely on LevelStarted having reached us (instant retry)
            distText.text = Mathf.RoundToInt(p * finishZ) + "m";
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
        void OnAir(float s)
        {
            if (s < 0f) { airText.gameObject.SetActive(false); return; }
            airText.gameObject.SetActive(true);
            airText.text = Services.T("hud.air", Mathf.RoundToInt(s * WhiskerSlope.Gameplay.PlayerController.AirCoinsPerSec));
        }

        void OnSpeed(float kmh)
        {
            int k = Mathf.RoundToInt(kmh);
            if (k == lastKmh) return;
            int prevKmh = lastKmh;
            lastKmh = k;
            speedText.SetKey("hud.kmh", k);
            speedFill.fillAmount = Mathf.Clamp01(kmh / (WhiskerSlope.Gameplay.PlayerController.MaxSpeed * 3.6f));
            if (level <= 1 && prevKmh >= 0)
            {
                if (k - prevKmh >= 18) SetGuide("tutorial.ramp_good", 3f);                              // just hit a ramp
                else if (k < 45 && lastProgress > 0.04f && guideT <= 0f) SetGuide("tutorial.low_speed", 3f);  // running out of speed
            }
        }

        void SetPaw(float p)
        {
            float w = ((RectTransform)bar.transform).rect.width;
            if (w <= 1f) w = 700f;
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
            if (questToastT > 0f)
            {
                questToastT -= Time.unscaledDeltaTime;
                if (questToastT <= 0f && questToast != null) questToast.SetActive(false);
            }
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
