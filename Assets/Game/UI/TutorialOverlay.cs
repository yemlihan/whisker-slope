// Whisker Slope - paused tutorial cards for level 1 and 2 (shown once per install, PlayerPrefs flag per level).
using System;
using UnityEngine;
using UnityEngine.UI;

namespace WhiskerSlope.UI
{
    public class TutorialOverlay : MonoBehaviour
    {
        // per level index (0-based): graphic kinds of the pages; text keys are tut.{level+1}.{page}.title / .body
        static readonly string[][] Pages = new string[][]
        {
            new[] { "slide", "ramp" },
            new[] { "coin", "bolt" },
        };

        static TutorialOverlay current;

        public static bool Needed(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= Pages.Length) return false;
            if (UIRoot.Instance == null || UIRoot.Instance.PopupLayer == null) return false;
            return PlayerPrefs.GetInt("tut_done_" + levelIndex, 0) == 0;
        }

        public static void Close()
        {
            if (current != null) { Destroy(current.gameObject); current = null; }
        }

        /// Shows the tutorial pages; onDone fires once after ANLADIM on the last page or after Atla.
        public static void Show(int levelIndex, Action onDone)
        {
            Close();
            var go = new GameObject("TutorialOverlay", typeof(RectTransform));
            go.transform.SetParent(UIRoot.Instance.PopupLayer, false);
            UIB.Stretch((RectTransform)go.transform);
            var t = go.AddComponent<TutorialOverlay>();
            t.level = levelIndex;
            t.onDone = onDone;
            current = t;
            t.BuildPage(0);
        }

        int level, page;
        Action onDone;
        RectTransform content, hintRoot;
        string hintKind;
        float anim;
        Image finger, ring;

        void BuildPage(int p)
        {
            page = p;
            if (content != null) Destroy(content.gameObject);
            string[] pages = Pages[level];
            bool last = p >= pages.Length - 1;
            string pre = "tut." + (level + 1) + "." + (p + 1);

            content = UIB.Rect("Content", transform);
            UIB.Stretch(content);
            var dim = UIB.Img(content, "Dimmer", UISprites.Solid(), new Color(0, 0, 0, 0.72f), true);   // blocks input to HUD + game
            UIB.Stretch(dim.rectTransform);

            var card = UIB.Img(content, "Card", UISprites.Panel(UIC.Dark), Color.white, true);
            UIB.At(card.rectTransform, 0.5f, 0.5f, 0, 0, 900, 1150);
            card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var sd = card.gameObject.AddComponent<Shadow>();
            sd.effectColor = new Color(0, 0, 0, 0.35f);
            sd.effectDistance = new Vector2(0, -12);

            var title = UIB.LText(card.transform, "Title", pre + ".title", UIType.H1, UIC.Gold, TextAnchor.MiddleCenter, true);
            UIB.At(title.GetComponent<RectTransform>(), 0.5f, 1f, 0, -50, 800, 130);

            hintRoot = UIB.Rect("Hint", card.transform);
            UIB.At(hintRoot, 0.5f, 1f, 0, -200, 760, 330);
            var hbg = UIB.Img(hintRoot, "Bg", UISprites.Rounded(null, UIC.Shade(UIC.Dark, 1.25f), UIC.Shade(UIC.Dark, 1.1f), UIC.Navy), Color.white, false);
            UIB.Stretch(hbg.rectTransform);
            BuildHint(pages[p]);

            var body = UIB.LText(card.transform, "Body", pre + ".body", UIType.Body, Color.white, TextAnchor.MiddleCenter, false);
            UIB.At(body.GetComponent<RectTransform>(), 0.5f, 1f, 0, -560, 800, 250);

            string key = last ? "tut.ok" : "tut.next";
            var btn = GlossyButton.Create(card.transform, "Confirm", last ? BtnColor.Green : BtnColor.Blue, key, 620, 150, UIType.Button, null,
                last ? (Action)Finish : Next, false);
            UIB.At((RectTransform)btn.transform, 0.5f, 0f, 0, 190, 620, 150);
            btn.Pulse = true;

            var skip = UIB.LText(card.transform, "Skip", "tut.skip", UIType.ButtonSmall, UIC.Gray, TextAnchor.MiddleCenter, false);
            var srt = skip.GetComponent<RectTransform>();
            UIB.At(srt, 0.5f, 0f, 0, 50, 320, 90);
            var hit = UIB.Rect("SkipHit", skip.transform);
            UIB.Stretch(hit);
            var sImg = hit.gameObject.AddComponent<Image>();   // transparent hit area (child: Text already is the Graphic)
            sImg.color = new Color(0, 0, 0, 0f);
            sImg.raycastTarget = true;
            var cc = hit.gameObject.AddComponent<ClickCatcher>();
            cc.OnClick = Finish;
        }

        void Next()
        {
            if (page + 1 < Pages[level].Length) BuildPage(page + 1);
            else Finish();
        }

        void Finish()
        {
            PlayerPrefs.SetInt("tut_done_" + level, 1);
            PlayerPrefs.Save();
            Action cb = onDone;
            onDone = null;
            if (current == this) current = null;
            Destroy(gameObject);
            if (cb != null) cb();
        }

        void BuildHint(string kind)
        {
            hintKind = kind;
            anim = 0f;
            finger = null; ring = null;
            if (kind == "slide")
            {
                var l = UIB.Img(hintRoot, "L", UISprites.Triangle(UIC.Gray), Color.white, false);
                UIB.At(l.rectTransform, 0.5f, 0.5f, -300, 0, 70, 90);
                l.rectTransform.localEulerAngles = new Vector3(0, 0, 90f);
                var r = UIB.Img(hintRoot, "R", UISprites.Triangle(UIC.Gray), Color.white, false);
                UIB.At(r.rectTransform, 0.5f, 0.5f, 300, 0, 70, 90);
                r.rectTransform.localEulerAngles = new Vector3(0, 0, -90f);
                ring = UIB.Img(hintRoot, "Ring", UISprites.FlatCircle(UIC.Gold), new Color(1, 1, 1, 0.4f), false);
                UIB.At(ring.rectTransform, 0.5f, 0.5f, 0, 0, 150, 150);
                finger = UIB.Img(hintRoot, "Finger", UISprites.FlatCircle(UIC.Cream), Color.white, false);
                UIB.At(finger.rectTransform, 0.5f, 0.5f, 0, 0, 100, 100);
            }
            else if (kind == "ramp")
            {
                for (int i = 0; i < 3; i++)
                {
                    var a = UIB.Img(hintRoot, "Up" + i, UISprites.Triangle(UIC.Green), Color.white, false);
                    UIB.At(a.rectTransform, 0.5f, 0.5f, (i - 1) * 190, 0, 110, 110);
                }
            }
            else
            {
                string icon = kind == "coin" ? "coin" : "bolt";
                var ic = UIIcons.Make(icon, hintRoot, 220);
                UIB.At(ic, 0.5f, 0.5f, 0, 0, 220, 220);
                finger = null;
            }
        }

        void Update()
        {
            if (hintRoot == null) return;
            anim += Time.unscaledDeltaTime;
            if (hintKind == "slide" && finger != null)
            {
                float x = Mathf.Sin(anim * 2.2f) * 260f;
                finger.rectTransform.anchoredPosition = new Vector2(x, 0f);
                float s = 150f + 20f * Mathf.Sin(anim * 6f);
                ring.rectTransform.sizeDelta = new Vector2(s, s);
                ring.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
            else if (hintKind == "ramp")
            {
                for (int i = 0; i < hintRoot.childCount; i++)
                {
                    var c = hintRoot.GetChild(i) as RectTransform;
                    if (c == null || !c.name.StartsWith("Up")) continue;
                    float ph = Mathf.Repeat(anim * 1.2f - i * 0.2f, 1f);
                    c.anchoredPosition = new Vector2((i - 1) * 190, Mathf.Lerp(-90f, 90f, ph));
                    var im = c.GetComponent<Image>();
                    im.color = new Color(1, 1, 1, Mathf.Sin(ph * Mathf.PI));
                }
            }
            else
            {
                float s = 1f + 0.12f * Mathf.Sin(anim * 5f);
                for (int i = 0; i < hintRoot.childCount; i++)
                {
                    var c = hintRoot.GetChild(i) as RectTransform;
                    if (c != null && c.name.StartsWith("icon_")) c.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        void OnDestroy() { if (current == this) current = null; }
    }
}
