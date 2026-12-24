// Whisker Slope - short story card shown once before the first level of each world (levels 1, 11, 21, ...).
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class StoryPopup : PopupBase
    {

        public static bool Due(int levelIndex)
        {
            if (levelIndex % 10 != 0) return false;
            int w = Mathf.Min(levelIndex / 10, 3);
            return PlayerPrefs.GetInt("ws_story_" + w, 0) == 0;
        }

        int level;
        protected override Vector2 CardSize { get { return new Vector2(900, 900); } }

        protected override void Build(RectTransform card)
        {
            level = Data is int ? (int)Data : 0;
            int w = Mathf.Min(level / 10, 3);
            PlayerPrefs.SetInt("ws_story_" + w, 1);
            PlayerPrefs.Save();

            var title = UIB.Txt(card, "Title", Services.T("story.title"), 64, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, -90, 800, 120);
            var body = UIB.Txt(card, "Body", Services.T("story.w" + w), 46, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(body.rectTransform, 0.5f, 0.5f, 0, 30, 780, 520);
            var go = GlossyButton.Create(card, "Go", BtnColor.Green, "pause.resume", 560, 140, UIType.Button, null, StartNow, false);
            UIB.At(go.GetComponent<RectTransform>(), 0.5f, 0f, 0, 120, 560, 140);
            go.Pulse = true;
        }

        void StartNow() { int i = level; var u = ui; Close(); u.BeginLevel(i); }
    }
}
