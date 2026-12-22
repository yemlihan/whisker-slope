// Whisker Slope - chest opening: tap the bouncing chest, coins burst out, optional "triple it" rewarded ad.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;
using WhiskerSlope.Economy;

namespace WhiskerSlope.UI
{
    public class ChestPopup : PopupBase
    {
        class Coin { public RectTransform rt; public Vector2 v; public float life; }

        protected override Vector2 CardSize { get { return new Vector2(1080, 1700); } }
        protected override bool CardBackground { get { return false; } }

        RectTransform card, chest;
        Text tapHint, amountText;
        GameObject panel;
        GlossyButton triple;
        readonly List<Coin> coins = new List<Coin>();
        bool opened, busy;
        int won, wonGems;
        float t, popT = -1f;

        protected override void Build(RectTransform c)
        {
            card = c;
            var hit = UIB.Img(card, "Hit", UISprites.Solid(), new Color(0, 0, 0, 0), true);
            UIB.Stretch(hit.rectTransform);
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(Tap);

            chest = UIIcons.Make("chest", card, 520);
            UIB.At(chest, 0.5f, 0.5f, 0, 200, 520, 520);
            tapHint = UIB.Txt(card, "Hint", Services.T("chest.tap"), 70, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(tapHint.rectTransform, 0.5f, 0.5f, 0, -170, 900, 100);
        }

        void Tap()
        {
            if (opened) return;
            int g;
            won = HomeUpgrades.OpenChest(out g);
            if (won <= 0) { Close(); return; }
            wonGems = g;
            opened = true; popT = 0f;
            Sfx.Play("reward");
            tapHint.gameObject.SetActive(false);
            for (int i = 0; i < 22; i++)
            {
                var ic = UIIcons.Make("coin", card, 90);
                UIB.At(ic, 0.5f, 0.5f, 0, 200, 90, 90);
                float a = Random.Range(0.2f, Mathf.PI - 0.2f);
                float sp = Random.Range(500f, 1100f);
                coins.Add(new Coin { rt = ic, v = new Vector2(Mathf.Cos(a) * sp * (Random.value < 0.5f ? 1f : -1f), Mathf.Sin(a) * sp), life = 0f });
            }
            Invoke("ShowPanel", 0.7f);
        }

        void ShowPanel()
        {
            if (this == null) return;
            var p = UIB.Img(card, "Panel", UISprites.Rounded(null, new Color(0.2f, 0.28f, 0.42f, 0.85f), new Color(0.12f, 0.2f, 0.34f, 0.85f), UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 0.5f, 0, -260, 760, 430);
            panel = p.gameObject;
            var got = UIB.LText(p.transform, "Got", "chest.gotit", 54, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(got.GetComponent<RectTransform>(), 0.5f, 1f, 0, -20, 700, 70);
            amountText = UIB.Txt(p.transform, "Amt", won.ToString(), 90, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(amountText.rectTransform, 0.5f, 1f, -40, -100, 500, 110);
            var ci = UIIcons.Make("coin", p.transform, 100);
            UIB.At(ci, 0.5f, 1f, 230, -105, 100, 100);
            if (wonGems > 0)
            {
                var gt = UIB.Txt(p.transform, "Gems", "+" + wonGems, 50, Color.white, TextAnchor.MiddleCenter, true);
                UIB.At(gt.rectTransform, 0.5f, 1f, -30, -205, 200, 64);
                var gi = UIIcons.Make("gem", p.transform, 70);
                UIB.At(gi, 0.5f, 1f, 60, -205, 70, 70);
            }
            if (Services.Ads != null)
            {
                triple = GlossyButton.Create(p.transform, "Triple", BtnColor.Orange, "chest.triple", 560, 110, 50, "ad", DoTriple, false);
                UIB.At(triple.GetComponent<RectTransform>(), 0.5f, 0f, 0, 30, 560, 110);
                triple.Pulse = true;
            }
            var cont = GlossyButton.Create(card, "Continue", BtnColor.Blue, "chest.continue", 620, 130, 56, null, Close, false);
            UIB.At(cont.GetComponent<RectTransform>(), 0.5f, 0.5f, 0, -600, 620, 130);
        }

        void DoTriple()
        {
            if (busy || Services.Ads == null) return;
            busy = true;
            Services.Ads.ShowRewarded("chest_triple", ok =>
            {
                busy = false;
                if (this == null || !ok) return;
                Services.Wallet.Add(CurrencyType.Coin, won * 2, "chest_triple");
                won *= 3;
                amountText.text = won.ToString();
                Sfx.Play("reward");
                if (triple != null) triple.gameObject.SetActive(false);
            });
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (chest == null) return;
            if (!opened)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 3.2f));
                chest.anchoredPosition = new Vector2(0, 200 + hop * 70f);
                chest.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6.4f) * 5f);
                float s = 1f + 0.05f * Mathf.Sin(t * 5f);
                chest.localScale = new Vector3(s, s, 1f);
                tapHint.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 4f));
            }
            else if (popT >= 0f)
            {
                popT += Time.unscaledDeltaTime;
                float s = popT < 0.25f ? 1f + popT * 2.4f : Mathf.Lerp(1.6f, 1.15f, Mathf.Clamp01((popT - 0.25f) * 3f));
                chest.localScale = new Vector3(s, s, 1f);
                chest.localRotation = Quaternion.identity;
                chest.anchoredPosition = new Vector2(0, 260);
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var c = coins[i];
                c.life += dt;
                c.v.y -= 1800f * dt;
                c.rt.anchoredPosition += c.v * dt;
                if (c.life > 1.6f) { Destroy(c.rt.gameObject); coins.RemoveAt(i); }
            }
        }
    }
}
