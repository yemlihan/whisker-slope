// Whisker Slope - short story card shown once before the first level of each world (levels 1, 11, 21, ...).
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class StoryPopup : PopupBase
    {
        static readonly string[] En =
        {
            "Whisker is in trouble! A grumpy man is chasing her, so she jumps onto a tray and slides down the green mountain to escape.",
            "The slope led into the busy city. Rooftops, cars and gaps everywhere - keep sliding, Whisker, he is still behind you!",
            "Snow! The tray flies faster on ice. The man is far behind now, but the mountain has more tricks in store.",
            "Down the drain and into the sewers! Follow the pipes and the splashes - home is somewhere on the other side."
        };
        static readonly string[] Tr =
        {
            "Whisker başı dertte! Huysuz bir adam kedinin peşinde. Kedi bir tepsiye atlayıp yeşil dağdan kayarak kaçıyor.",
            "Yamaç kalabalık şehre çıktı. Her yerde çatılar, arabalar ve boşluklar var. Kay Whisker, adam hâlâ arkanda!",
            "Kar! Buzda tepsi daha hızlı uçuyor. Adam çok geride kaldı ama dağın daha çok sürprizi var.",
            "Gider borusundan kanalizasyona! Boruları ve sıçrayan suları takip et, ev öbür tarafta bir yerde."
        };

        public static string[] TextsFor(string lang) { return lang != null && lang.StartsWith("tr") ? Tr : En; }

        public static bool Due(int levelIndex)
        {
            if (levelIndex % 10 != 0) return false;
            int w = Mathf.Min(levelIndex / 10, En.Length - 1);
            return PlayerPrefs.GetInt("ws_story_" + w, 0) == 0;
        }

        int level;
        protected override Vector2 CardSize { get { return new Vector2(900, 900); } }

        protected override void Build(RectTransform card)
        {
            level = Data is int ? (int)Data : 0;
            int w = Mathf.Min(level / 10, En.Length - 1);
            PlayerPrefs.SetInt("ws_story_" + w, 1);
            PlayerPrefs.Save();
            string lang = Services.Loc != null ? Services.Loc.Language : "en";
            string[] txt = TextsFor(lang);

            var title = UIB.Txt(card, "Title", lang.StartsWith("tr") ? "Whisker'ın Hikâyesi" : "Whisker's Story", 64, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, -90, 800, 120);
            var body = UIB.Txt(card, "Body", txt[w], 46, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(body.rectTransform, 0.5f, 0.5f, 0, 30, 780, 520);
            var go = GlossyButton.Create(card, "Go", BtnColor.Green, "pause.resume", 560, 140, UIType.Button, null, StartNow, false);
            UIB.At(go.GetComponent<RectTransform>(), 0.5f, 0f, 0, 120, 560, 140);
            go.Pulse = true;
        }

        void StartNow() { int i = level; var u = ui; Close(); u.BeginLevel(i); }
    }
}
