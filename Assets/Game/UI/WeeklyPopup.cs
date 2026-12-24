// Whisker Slope - weekly climb + paw album popup.
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;
using WhiskerSlope.Economy;

namespace WhiskerSlope.UI
{
    public class WeeklyPopup : PopupBase
    {
        RectTransform body;
        protected override Vector2 CardSize { get { return new Vector2(960, 1560); } }

        protected override void Build(RectTransform card)
        {
            var title = UIB.Banner(card, "Title", "weekly.title", 760, 120, UIC.Purple, 62);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 55, 700, 120);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);
            body = UIB.Rect("Body", card);
            UIB.At(body, 0.5f, 1f, 0, -110, 880, 1420);
            Fill();
        }

        void Fill()
        {
            for (int i = body.childCount - 1; i >= 0; i--) Destroy(body.GetChild(i).gameObject);
            WeeklyAlbum.EnsureWeek();

            // weekly climb
            var h = UIB.Txt(body, "WHead", Services.T("weekly.head"), UIType.Label, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(h.rectTransform, 0f, 1f, 0, -10, 560, 60);
            int s = WeeklyAlbum.SecondsLeft();
            var tl = UIB.Txt(body, "WTime", Services.T("weekly.left", s / 86400, (s % 86400) / 3600), UIType.Small, UIC.Navy, TextAnchor.MiddleRight, false);
            UIB.At(tl.rectTransform, 1f, 1f, 0, -10, 300, 60);
            var info = UIB.Txt(body, "WInfo", Services.T("weekly.info"), UIType.Small, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(info.rectTransform, 0f, 1f, 0, -66, 880, 50);

            int pts = WeeklyAlbum.Points;
            int max = WeeklyAlbum.Weekly[WeeklyAlbum.Weekly.Length - 1].need;
            var bar = ProgressBar.Create(body, "WBar", 880, 52, UIC.Purple);
            UIB.At(bar.GetComponent<RectTransform>(), 0.5f, 1f, 0, -150, 880, 52);
            bar.Value = Mathf.Clamp01(pts / (float)max);
            var bt = UIB.Txt(bar.transform, "Count", pts + " / " + max, UIType.Small, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(bt.rectTransform);
            for (int i = 0; i < WeeklyAlbum.Weekly.Length; i++)
            {
                int idx = i; var m = WeeklyAlbum.Weekly[i];
                Cell(-i * 300f + 0f, i, 3, -230f, 280f, m.need.ToString(), m.gems, m.reward, WeeklyAlbum.WeeklyDone(i), WeeklyAlbum.WeeklyClaimed(i), () => Claim(WeeklyAlbum.ClaimWeekly(idx), m.gems, m.reward));
            }

            // album
            var ah = UIB.Txt(body, "AHead", Services.T("album.head", WeeklyAlbum.Cards, UIData.LevelCount), UIType.Label, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(ah.rectTransform, 0f, 1f, 0, -560, 880, 60);
            int n = UIData.LevelCount;
            for (int i = 0; i < n; i++)
            {
                int c = i % 5, r = i / 5;
                int st = WeeklyAlbum.StarsOf(i);
                Color col = st >= 3 ? new Color(1f, 0.82f, 0.25f, 1f) : (st == 2 ? new Color(0.78f, 0.84f, 0.92f, 1f) : (st == 1 ? new Color(0.86f, 0.62f, 0.4f, 1f) : new Color(0.72f, 0.74f, 0.78f, 1f)));
                var p = UIB.Img(body, "Card" + i, UISprites.Rounded(null, UIC.Lighten(col, 0.2f), UIC.Shade(col, 0.9f), UIC.Navy), Color.white, false);
                UIB.At(p.rectTransform, 0f, 1f, c * 178f, -630f - r * 168f, 164f, 154f);
                var num = UIB.Txt(p.transform, "N", st > 0 ? (i + 1).ToString() : "?", UIType.H2, st > 0 ? UIC.Navy : Color.white, TextAnchor.MiddleCenter, st == 0);
                UIB.At(num.rectTransform, 0.5f, 1f, 0, -8, 160, 90);
                for (int k = 0; k < 3; k++)
                {
                    var sm = UIB.Img(p.transform, "S" + k, UISprites.Star(k < st), Color.white, false);
                    UIB.At(sm.rectTransform, 0.5f, 0f, (k - 1) * 42f, 8, 40, 40);
                }
            }
            for (int i = 0; i < WeeklyAlbum.Album.Length; i++)
            {
                int idx = i; var m = WeeklyAlbum.Album[i];
                Cell(0f, i, 4, -1330f, 212f, m.need.ToString(), m.gems, m.reward, WeeklyAlbum.AlbumDone(i), WeeklyAlbum.AlbumClaimed(i), () => Claim(WeeklyAlbum.ClaimAlbum(idx), m.gems, m.reward));
            }
        }

        // one milestone tile: need, reward icon + amount, claim button state
        void Cell(float unused, int i, int cols, float y, float w, string need, bool gems, int reward, bool done, bool claimed, System.Action act)
        {
            float gap = (880f - cols * w) / (cols - 1);
            Color baseC = claimed ? new Color(0.84f, 0.88f, 0.86f, 1f) : (done ? new Color(0.86f, 0.97f, 0.78f, 1f) : UIC.Cream);
            var p = UIB.Img(body, "M" + y + "_" + i, UISprites.Rounded(null, UIC.Lighten(baseC, 0.2f), UIC.Shade(baseC, 0.94f), done && !claimed ? UIC.Green : UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 0f, 1f, i * (w + gap), y, w, 190f);
            var nt = UIB.Txt(p.transform, "Need", need, UIType.Body, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(nt.rectTransform, 0.5f, 1f, 0, -8, w, 50);
            var ic = UIIcons.Make(gems ? "gem" : "coin", p.transform, 46);
            UIB.At(ic, 0.5f, 1f, -w * 0.22f, -76, 46, 46);
            var rt = UIB.Txt(p.transform, "Rew", "+" + reward, UIType.Small, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(rt.rectTransform, 0.5f, 1f, w * 0.12f, -76, w * 0.5f, 46);
            var btn = GlossyButton.Create(p.transform, "Claim", claimed || !done ? BtnColor.Gray : BtnColor.Green, claimed ? "quests.done" : "quests.claim", w - 24, 66, UIType.ButtonSmall, null, act, false);
            UIB.At(btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 10, w - 24, 66);
            btn.Interactable = done && !claimed;
            if (done && !claimed) btn.Pulse = true;
        }

        void Claim(bool ok, bool gems, int amount)
        {
            if (!ok) return;
            Sfx.Play("reward");
            Fill();
            ui.OpenPopup<RewardPopup>(new RewardData { kind = gems ? "gem" : "coin", amount = amount });
        }
    }
}
