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
        protected override Vector2 CardSize { get { return new Vector2(1000, 1200); } }

        protected override void Build(RectTransform card)
        {
            Quests.EnsureToday();
            var title = UIB.Banner(card, "Title", "quests.title", 860, 140, UIC.Green, 62);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 65, 860, 140);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            list = UIB.Rect("List", card);
            UIB.At(list, 0.5f, 1f, 0, -130, 920, 1000);
            Fill();
        }

        void Fill()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            for (int i = 0; i < Quests.Count; i++) Row(i, -i * 330f);
        }

        void Row(int i, float y)
        {
            Quests.Def q = Quests.Get(i);
            int prog = Quests.Progress(i);
            bool done = prog >= q.target;
            bool claimed = Quests.IsClaimed(i);

            var p = UIB.Img(list, "Quest" + i, UISprites.CreamPanel(), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 1f, 0, y, 900, 300);

            var ic = UIIcons.Make(Quests.IconFor(q.type), p.transform, 110);
            UIB.At(ic, 0f, 1f, 30, -30, 110, 110);

            var desc = UIB.Txt(p.transform, "Desc", Quests.Describe(i), 42, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(desc.rectTransform, 0f, 1f, 170, -24, 480, 100);

            var bar = ProgressBar.Create(p.transform, "Bar", 480, 56, done ? UIC.Green : UIC.Blue);
            UIB.At(bar.GetComponent<RectTransform>(), 0f, 0f, 170, 40, 480, 56);
            bar.Value = prog / (float)Mathf.Max(1, q.target);
            var bt = UIB.Txt(bar.transform, "Count", prog + "/" + q.target, 34, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(bt.rectTransform);

            var ri = UIIcons.Make(q.gems ? "gem" : "coin", p.transform, 60);
            UIB.At(ri, 1f, 1f, -190, -30, 60, 60);
            var rt = UIB.Txt(p.transform, "Reward", "+" + q.reward, 46, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(rt.rectTransform, 1f, 1f, -125, -30, 110, 60);

            int idx = i;
            var btn = GlossyButton.Create(p.transform, "Claim", claimed || !done ? BtnColor.Gray : BtnColor.Green, claimed ? "quests.done" : "quests.claim", 240, 100, 36, null, () => OnClaim(idx), false);
            UIB.At(btn.GetComponent<RectTransform>(), 1f, 0f, -30, 36, 240, 100);
            btn.Interactable = done && !claimed;
            if (done && !claimed) btn.Pulse = true;
        }

        void OnClaim(int i)
        {
            if (!Quests.Claim(i)) return;
            Sfx.Play("reward");
            Quests.Def q = Quests.Get(i);
            ui.Toast(Services.T(q.gems ? "reward.gems" : "reward.coins", q.reward));
            Fill();
        }
    }
}
