// Whisker Slope - generic "you got a reward" popup: big icon bounces in, amount, Collect button, coin burst.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public class RewardData
    {
        public string kind = "coin";   // "coin" or "gem"
        public int amount;
        public int gems;               // optional extra gems line (grand gift)
    }

    public class RewardPopup : PopupBase
    {
        class Spark { public RectTransform rt; public Vector2 v; public float life; }

        protected override Vector2 CardSize { get { return new Vector2(1000, 1100); } }
        protected override bool CardBackground { get { return false; } }
        protected override float DimAlpha { get { return 0.9f; } }

        RectTransform icon;
        readonly List<Spark> sparks = new List<Spark>();
        float t;

        protected override void Build(RectTransform card)
        {
            RewardData d = Data as RewardData ?? new RewardData();
            string kind = d.kind == "gem" ? "gem" : "coin";

            var title = UIB.LText(card, "Title", "reward.title", UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(title.GetComponent<RectTransform>(), 0.5f, 1f, 0, -40, 900, 90);

            icon = UIIcons.Make(kind, card, 380);
            UIB.At(icon, 0.5f, 1f, 0, -170, 380, 380);
            icon.localScale = Vector3.zero;

            var amt = UIB.Txt(card, "Amount", "+" + d.amount, UIType.H1, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(amt.rectTransform, 0.5f, 1f, 0, -580, 700, 110);

            float y = -580f;
            if (d.gems > 0)
            {
                y = -700f;
                var gt = UIB.Txt(card, "Gems", "+" + d.gems, UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
                UIB.At(gt.rectTransform, 0.5f, 1f, 50, y, 300, 90);
                var gi = UIIcons.Make("gem", card, 100);
                UIB.At(gi, 0.5f, 1f, -110, y + 5, 100, 100);
            }

            var ok = GlossyButton.Create(card, "Collect", BtnColor.Green, "reward.collect", 640, 150, UIType.Button, null, Close, false);
            UIB.At(ok.GetComponent<RectTransform>(), 0.5f, 1f, 0, y - 190f, 640, 150);
            ok.Pulse = true;

            Sfx.Play("reward");
            for (int i = 0; i < 18; i++)
            {
                var ic = UIIcons.Make(kind, card, 80);
                UIB.At(ic, 0.5f, 1f, 0, -360, 80, 80);
                float a = Random.Range(0.2f, Mathf.PI - 0.2f);
                float sp = Random.Range(500f, 1100f);
                sparks.Add(new Spark { rt = ic, v = new Vector2(Mathf.Cos(a) * sp * (Random.value < 0.5f ? 1f : -1f), Mathf.Sin(a) * sp) });
            }
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (icon != null)
            {
                float k = Mathf.Clamp01(t / 0.45f);
                float x = k - 1f;
                float e = 1f + 2.70158f * x * x * x + 1.70158f * x * x;   // back-out bounce
                float s = Mathf.LerpUnclamped(0f, 1f, e);
                if (k >= 1f) s = 1f + 0.04f * Mathf.Sin((t - 0.45f) * 4f);
                icon.localScale = new Vector3(s, s, 1f);
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var c = sparks[i];
                c.life += dt;
                c.v.y -= 1800f * dt;
                c.rt.anchoredPosition += c.v * dt;
                if (c.life > 1.4f) { Destroy(c.rt.gameObject); sparks.RemoveAt(i); }
            }
        }
    }
}
