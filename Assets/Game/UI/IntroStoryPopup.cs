// Whisker Slope - 5-panel illustrated intro story, shown once before the very first level.
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class IntroStoryPopup : PopupBase
    {
        const int Panels = 5;
        static readonly string[] En =
        {
            "Whisker was just having her breakfast...",
            "...when a grumpy man came stomping in. Eek!",
            "A tray flew out from under his foot!",
            "Whisker hopped on and shot out the door, down the snowy hill.",
            "Now slide, grab the coins and escape. Let's go!"
        };
        static readonly string[] Tr =
        {
            "Whisker tam kahvaltısını yapıyordu...",
            "...derken huysuz bir adam hışımla içeri girdi. Eyvah!",
            "Ayağının altından bir tepsi fırladı!",
            "Whisker tepsiye atladı ve kapıdan karlı yamaca fırladı.",
            "Şimdi kay, altınları topla ve kaç. Hadi!"
        };

        public static bool Due(int levelIndex) { return levelIndex == 0 && PlayerPrefs.GetInt("ws_intro_story", 0) == 0; }

        int level, page;
        Image pic; Text cap; Sprite[] sprites = new Sprite[Panels];
        string[] txt;
        protected override Vector2 CardSize { get { return new Vector2(1000, 1760); } }
        protected override bool CardBackground { get { return false; } }
        protected override float DimAlpha { get { return 0.95f; } }

        protected override void Build(RectTransform card)
        {
            level = Data is int ? (int)Data : 0;
            PlayerPrefs.SetInt("ws_intro_story", 1); PlayerPrefs.SetInt("ws_story_0", 1); PlayerPrefs.Save();
            string lang = Services.Loc != null ? Services.Loc.Language : "en";
            txt = lang.StartsWith("tr") ? Tr : En;
            for (int i = 0; i < Panels; i++)
            {
                var t = Resources.Load<Texture2D>("Story/story" + (i + 1));
                if (t != null) sprites[i] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            }
            pic = UIB.Img(card, "Pic", sprites[0], Color.white, true);
            UIB.At(pic.rectTransform, 0.5f, 1f, 0, -10, 900, 1600);
            var strip = UIB.Img(card, "Strip", null, new Color(0, 0, 0, 0.6f), false);
            UIB.At(strip.rectTransform, 0.5f, 1f, 0, -1490, 900, 220);
            cap = UIB.Txt(card, "Cap", txt[0], 50, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(cap.rectTransform, 0.5f, 1f, 0, -1490, 840, 200);
            var go = GlossyButton.Create(card, "Next", BtnColor.Green, "complete.next", 520, 130, UIType.Button, null, Next, false);
            UIB.At(go.GetComponent<RectTransform>(), 0.5f, 0f, 0, 20, 520, 130);
            go.Pulse = true;
            var tap = pic.gameObject.AddComponent<Button>(); tap.onClick.AddListener(Next);
        }

        void Next()
        {
            page++;
            if (page >= Panels) { int i = level; var u = ui; Close(); u.BeginLevel(i); return; }
            pic.sprite = sprites[page];
            cap.text = txt[page];
        }
    }
}
