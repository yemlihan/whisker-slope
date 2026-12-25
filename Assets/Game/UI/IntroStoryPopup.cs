// Whisker Slope - 5-panel illustrated intro story, shown once before the very first level.
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class IntroStoryPopup : PopupBase
    {
        const int Panels = 5;
        public static bool Due(int levelIndex) { return levelIndex == 0 && PlayerPrefs.GetInt("ws_intro_story", 0) == 0; }

        int level, page;
        Image pic, fade; Text cap; Sprite[] sprites = new Sprite[Panels];
        string full = ""; bool typed; Coroutine run;
        protected override Vector2 CardSize { get { return new Vector2(1000, 1760); } }
        protected override bool CardBackground { get { return false; } }
        protected override float DimAlpha { get { return 0.97f; } }

        protected override void Build(RectTransform card)
        {
            level = Data is int ? (int)Data : 0;
            PlayerPrefs.SetInt("ws_intro_story", 1); PlayerPrefs.SetInt("ws_story_0", 1); PlayerPrefs.Save();
            for (int i = 0; i < Panels; i++)
            {
                var t = Resources.Load<Texture2D>("Story/story" + (i + 1));
                if (t != null) sprites[i] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            }
            // clipped frame so the slow camera zoom never leaves the picture area
            var frame = UIB.Img(card, "Frame", null, Color.black, false);
            UIB.At(frame.rectTransform, 0.5f, 1f, 0, -10, 810, 1440);
            frame.gameObject.AddComponent<RectMask2D>();
            pic = UIB.Img(frame.rectTransform, "Pic", sprites[0], Color.white, true);
            UIB.At(pic.rectTransform, 0.5f, 0.5f, 0, 0, 810, 1440);
            var strip = UIB.Img(frame.rectTransform, "Strip", null, new Color(0, 0, 0, 0.62f), false);
            UIB.At(strip.rectTransform, 0.5f, 0f, 0, 0, 810, 270);
            cap = UIB.Txt(frame.rectTransform, "Cap", "", 48, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(cap.rectTransform, 0.5f, 0f, 0, 0, 750, 250);
            fade = UIB.Img(frame.rectTransform, "Fade", null, Color.black, false);
            UIB.At(fade.rectTransform, 0.5f, 0.5f, 0, 0, 810, 1440);
            fade.raycastTarget = false; strip.raycastTarget = false;
            var go = GlossyButton.Create(card, "Next", BtnColor.Green, "complete.next", 520, 130, UIType.Button, null, Next, false);
            UIB.At(go.GetComponent<RectTransform>(), 0.5f, 0f, 0, 20, 520, 130);
            go.Pulse = true;
            var tap = pic.gameObject.AddComponent<Button>(); tap.onClick.AddListener(Next);
            run = StartCoroutine(Play(0));
        }

        System.Collections.IEnumerator Play(int p)
        {
            pic.sprite = sprites[p];
            full = Services.T("intro.p" + (p + 1)); cap.text = ""; typed = false;
            float dir = (p % 2 == 0) ? 1f : -1f;
            float dur = 9f, el = 0f; int shown = 0; float typeT = 0f;
            while (true)
            {
                float dt = Time.unscaledDeltaTime; el += dt;
                float k = Mathf.Clamp01(el / dur); k = k * k * (3f - 2f * k);
                float sc = 1.02f + 0.16f * k;
                pic.rectTransform.localScale = new Vector3(sc, sc, 1f);
                pic.rectTransform.anchoredPosition = new Vector2(dir * (-30f + 60f * k), 25f - 50f * k);
                fade.color = new Color(0, 0, 0, Mathf.Clamp01(1f - el / 0.6f));
                if (!typed && el > 0.5f)
                {
                    typeT += dt * 38f; int n = Mathf.Min(full.Length, (int)typeT);
                    if (n != shown) { shown = n; cap.text = full.Substring(0, n); }
                    if (n >= full.Length) typed = true;
                }
                if (typed && el > dur * 0.5f && el > 0.5f + full.Length / 38f + 2.2f) break;
                yield return null;
            }
            yield return Advance();
        }

        System.Collections.IEnumerator Advance()
        {
            for (float f = 0; f < 0.4f; f += Time.unscaledDeltaTime) { fade.color = new Color(0, 0, 0, f / 0.4f); yield return null; }
            page++;
            if (page >= Panels) { int i = level; var u = ui; Close(); u.BeginLevel(i); yield break; }
            run = StartCoroutine(Play(page));
        }

        void Next()
        {
            if (!typed) { typed = true; cap.text = full; return; }
            if (run != null) StopAllCoroutines();
            run = StartCoroutine(Advance());
        }
    }
}
