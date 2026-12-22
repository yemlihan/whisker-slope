// Whisker Slope - limited-time winter calendar (24 daily gifts + a grand gift on day 25).
using System;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    public static class CalendarData
    {
        public const int Days = 24;
        const int Window = 26;                        // event length in days
        static readonly int[] GemDays = { 3, 9, 16 }; // days 4, 10, 17 give gems

        static long Today() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400; }

        public static int TodayIndex()
        {
            SaveData d = Services.Save != null ? Services.Save.Data : null;
            if (d == null) return -1;
            if (d.calStartDay < 0) { d.calStartDay = Today(); Services.Save.Save(); }
            return (int)(Today() - d.calStartDay);
        }
        public static bool Active
        {
            get { SaveData d = Services.Save != null ? Services.Save.Data : null; if (d == null) return false; int t = TodayIndex(); return t < Window && !d.calFinalClaimed; }
        }
        public static long SecondsLeft()
        {
            SaveData d = Services.Save != null ? Services.Save.Data : null;
            if (d == null) return 0;
            TodayIndex();
            long left = (d.calStartDay + Window) * 86400 - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return left > 0 ? left : 0;
        }
        public static bool IsOpened(int i) { return (Services.Save.Data.calOpenedMask & (1 << i)) != 0; }
        public static int OpenedCount() { int n = 0; for (int i = 0; i < Days; i++) if (IsOpened(i)) n++; return n; }
        public static bool IsGem(int i) { return Array.IndexOf(GemDays, i) >= 0; }
        public static int Amount(int i) { return IsGem(i) ? 5 + 5 * Array.IndexOf(GemDays, i) : 100 + 25 * i; }
        public static bool TodayUnopened()
        {
            int t = TodayIndex();
            return Active && t >= 0 && t < Days && !IsOpened(t);
        }
        public static void Grant(int i)
        {
            Services.Save.Data.calOpenedMask |= (1 << i);
            if (IsGem(i)) Services.Wallet.Add(CurrencyType.Gem, Amount(i), "calendar");
            else Services.Wallet.Add(CurrencyType.Coin, Amount(i), "calendar");
            Services.Save.Save();
        }
        public static void GrantFinal()
        {
            var d = Services.Save.Data;
            Services.Wallet.Add(CurrencyType.Coin, 3000, "calendar");
            Services.Wallet.Add(CurrencyType.Gem, 100, "calendar");
            if (!d.ownedItems.Contains("tray_skate")) d.ownedItems.Add("tray_skate");
            d.calFinalClaimed = true;
            Services.Save.Save();
        }
        public static string TimeText(long s)
        {
            return s >= 86400 ? (s / 86400) + "d " + ((s % 86400) / 3600) + "h" : (s / 3600) + ":" + ((s % 3600) / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }

    public class CalendarPopup : PopupBase
    {
        RectTransform grid;
        ProgressBar bar;
        Text barText;
        bool busy;
        protected override Vector2 CardSize { get { return new Vector2(1000, 1560); } }

        protected override void Build(RectTransform card)
        {
            var title = UIB.Banner(card, "Title", "cal.title", 860, 140, UIC.Green, 62);
            UIB.At(title.rectTransform, 0.5f, 1f, 0, 65, 860, 140);
            var close = GlossyButton.Create(card, "Close", BtnColor.Red, null, 100, 100, 40, "x", Close, false);
            UIB.At(close.GetComponent<RectTransform>(), 1f, 1f, 10, 30, 100, 100);

            var info = UIB.Img(card, "Info", UISprites.CreamPanel(), Color.white, false);
            UIB.At(info.rectTransform, 0.5f, 1f, 0, -110, 900, 230);
            var it = UIB.LText(info.transform, "Txt", "cal.info", 36, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(it.GetComponent<RectTransform>(), 0.5f, 1f, 0, -14, 860, 110);
            bar = ProgressBar.Create(info.transform, "Bar", 800, 56, UIC.Green);
            UIB.At(bar.GetComponent<RectTransform>(), 0.5f, 0f, 0, 22, 800, 56);
            barText = UIB.Txt(bar.transform, "Count", "", 34, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(barText.rectTransform);

            grid = UIB.Rect("Grid", card);
            UIB.At(grid, 0.5f, 1f, 0, -370, 900, 1100);
            Fill();
        }

        void Fill()
        {
            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            int today = CalendarData.TodayIndex();
            int opened = CalendarData.OpenedCount();
            bar.Value = opened / (float)CalendarData.Days;
            barText.text = opened + "/" + CalendarData.Days;

            float w = 140f, h = 190f, gap = 12f;
            for (int i = 0; i < CalendarData.Days; i++)
            {
                int col = i % 6, row = i / 6;
                Tile(i, -(450f) + col * (w + gap) + w * 0.5f - 0f, -row * (h + gap), w, h, today);
            }
            FinalTile(-(4f * (h + gap)) - 20f, opened == CalendarData.Days);
        }

        void Tile(int i, float cx, float cy, float w, float h, int today)
        {
            bool opened = CalendarData.IsOpened(i);
            bool avail = !opened && i <= today;
            bool special = CalendarData.IsGem(i);
            Color c = opened ? new Color(0.62f, 0.72f, 0.66f, 1f) : avail ? (i == today ? new Color(0.45f, 0.85f, 0.35f, 1f) : new Color(0.9f, 0.45f, 0.4f, 1f)) : special ? new Color(1f, 0.86f, 0.35f, 1f) : new Color(0.55f, 0.68f, 0.9f, 1f);
            var p = UIB.Img(grid, "Day" + (i + 1), UISprites.Rounded(null, UIC.Lighten(c, 0.22f), c, i == today && avail ? UIC.Orange : UIC.Navy), Color.white, true);
            UIB.At(p.rectTransform, 0.5f, 1f, cx, cy, w, h);
            p.rectTransform.pivot = new Vector2(0.5f, 1f);
            int idx = i;
            GlossyButton.Attach(p, () => OnTile(idx));

            var ic = UIIcons.Make(special ? "gem" : "coin", p.transform, 70);
            UIB.At(ic, 0.5f, 1f, 0, -12, 70, 70);
            var num = UIB.Txt(p.transform, "N", (i + 1).ToString(), UIType.Label, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(num.rectTransform, 0.5f, 1f, 0, -88, w - 10, 48);
            var amt = UIB.Txt(p.transform, "A", "+" + CalendarData.Amount(i), UIType.Small, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(amt.rectTransform, 0.5f, 0f, 0, 10, w - 10, 36);
            if (opened) { var ck = UIIcons.Make("check", p.transform, 50); UIB.At(ck, 1f, 1f, -2, -2, 50, 50); }
            else if (!avail) { var lk = UIIcons.Make("lock", p.transform, 44); UIB.At(lk, 1f, 1f, -4, -4, 44, 44); }
        }

        void FinalTile(float cy, bool ready)
        {
            bool claimed = Services.Save.Data.calFinalClaimed;
            Color c = ready ? new Color(1f, 0.86f, 0.3f, 1f) : new Color(0.72f, 0.74f, 0.8f, 1f);
            var p = UIB.Img(grid, "Final", UISprites.Rounded(null, UIC.Lighten(c, 0.22f), c, ready ? UIC.Orange : UIC.Navy), Color.white, true);
            UIB.At(p.rectTransform, 0.5f, 1f, 0, cy, 900, 190);
            p.rectTransform.pivot = new Vector2(0.5f, 1f);
            GlossyButton.Attach(p, OnFinal);
            var big = UIB.Txt(p.transform, "D", "25", 90, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(big.rectTransform, 0f, 0.5f, 40, 0, 190, 150);
            var t1 = UIB.LText(p.transform, "T1", "cal.final", 50, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(t1.GetComponent<RectTransform>(), 0f, 1f, 260, -24, 600, 70);
            var t2 = UIB.LText(p.transform, "T2", "cal.final.sub", 36, UIC.Navy, TextAnchor.MiddleLeft, false);
            UIB.At(t2.GetComponent<RectTransform>(), 0f, 0f, 260, 24, 600, 60);
            if (claimed) { var ck = UIIcons.Make("check", p.transform, 100); UIB.At(ck, 1f, 0.5f, -30, 0, 100, 100); }
            else if (!ready) { var lk = UIIcons.Make("lock", p.transform, 80); UIB.At(lk, 1f, 0.5f, -30, 0, 80, 80); }
        }

        void OnTile(int i)
        {
            if (busy || CalendarData.IsOpened(i)) return;
            int today = CalendarData.TodayIndex();
            if (i > today) { ui.Toast(Services.T("cal.wait", i + 1)); return; }
            if (i == today || Services.Ads == null) { Open(i); return; }
            busy = true;                                   // missed day: watch a rewarded ad to open it
            Services.Ads.ShowRewarded("calendar_day", ok =>
            {
                busy = false;
                if (this != null && ok) Open(i);
            });
        }

        void Open(int i)
        {
            CalendarData.Grant(i);
            Sfx.Play("reward");
            ui.OpenPopup<RewardPopup>(new RewardData { kind = CalendarData.IsGem(i) ? "gem" : "coin", amount = CalendarData.Amount(i) });
            Fill();
        }

        void OnFinal()
        {
            if (Services.Save.Data.calFinalClaimed) return;
            if (CalendarData.OpenedCount() < CalendarData.Days) { ui.Toast(Services.T("cal.need")); return; }
            CalendarData.GrantFinal();
            Sfx.Play("win");
            ui.OpenPopup<RewardPopup>(new RewardData { kind = "coin", amount = 3000, gems = 100 });
            Fill();
        }
    }
}
