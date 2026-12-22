// Whisker Slope - daily quests popup (3 quests, progress bars, claim buttons).
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;
using WhiskerSlope.Economy;

namespace WhiskerSlope.UI
{
    public class QuestsPopup : PopupBase
    {
        RectTransform list;
        protected override Vector2 CardSize { get { return new Vector2(1000, 1160); } }

        protected override void Build(RectTransform card)
        {
            Quests.EnsureToday();
            var title = UIB.Banner(card, "Title", "quests.title", 760, 120, UIC.Green, 62);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 760, 120);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            list = UIB.Rect("List", card);
            UIB.At(list, 0.5f, 1f, 0, -130, 920, 1000);
            Fill();
        }

        void Fill()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            for (int i = 0; i < Quests.Count; i++) Row(i, -i * 316f);
        }

        void Row(int i, float y)
        {
            Quests.Def q = Quests.Get(i);
            int prog = Mathf.Min(Quests.Progress(i), q.target);
            bool done = prog >= q.target;
            bool claimed = Quests.IsClaimed(i);

            Color baseC = claimed ? new Color(0.84f, 0.88f, 0.86f, 1f) : (done ? new Color(0.86f, 0.97f, 0.78f, 1f) : UIC.Cream);
            var p = UIB.Img(list, "Quest" + i, UISprites.Rounded(null, UIC.Lighten(baseC, 0.2f), UIC.Shade(baseC, 0.94f), done && !claimed ? UIC.Green : UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 1f, 0, y, 900, 290);

            var disc = UIB.Img(p.transform, "IconBg", UISprites.FlatCircle(done ? UIC.Green : UIC.Blue), Color.white, false);
            UIB.At(disc.rectTransform, 0f, 0.5f, 30, 0, 130, 130);
            var ic = UIIcons.Make(Quests.IconFor(q.type), disc.transform, 84);
            UIB.At(ic, 0.5f, 0.5f, 0, 0, 84, 84);

            var desc = UIB.Txt(p.transform, "Desc", Quests.Describe(i), UIType.Label, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(desc.rectTransform, 0f, 1f, 190, -26, 440, 100);

            var bar = ProgressBar.Create(p.transform, "Bar", 440, 52, done ? UIC.Green : UIC.Blue);
            UIB.At(bar.GetComponent<RectTransform>(), 0f, 0f, 190, 44, 440, 52);
            bar.Value = prog / (float)Mathf.Max(1, q.target);
            var bt = UIB.Txt(bar.transform, "Count", prog + "/" + q.target, UIType.Small, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(bt.rectTransform);

            var ri = UIIcons.Make(q.gems ? "gem" : "coin", p.transform, 56);
            UIB.At(ri, 1f, 1f, -150, -30, 56, 56);
            var rt = UIB.Txt(p.transform, "Reward", "+" + q.reward, UIType.Body, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(rt.rectTransform, 1f, 1f, -90, -30, 80, 56);

            int idx = i;
            var btn = GlossyButton.Create(p.transform, "Claim", claimed || !done ? BtnColor.Gray : BtnColor.Green, claimed ? "quests.done" : "quests.claim", 220, 100, UIType.ButtonSmall, null, () => OnClaim(idx), false);
            UIB.At(btn.GetComponent<RectTransform>(), 1f, 0f, -24, 34, 220, 100);
            btn.Interactable = done && !claimed;
            if (done && !claimed) btn.Pulse = true;
        }

        void OnClaim(int i)
        {
            if (!Quests.Claim(i)) return;
            Sfx.Play("reward");
            Quests.Def q = Quests.Get(i);
            Fill();
            ui.OpenPopup<RewardPopup>(new RewardData { kind = q.gems ? "gem" : "coin", amount = q.reward });
        }
    }
}
