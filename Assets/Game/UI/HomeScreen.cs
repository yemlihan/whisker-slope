// Whisker Slope - main menu: currencies, run chest, side buttons, event buttons, upgrade cards, tap to play.
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;
using WhiskerSlope.Economy;

namespace WhiskerSlope.UI
{
    public class HomeScreen : ScreenBase
    {
        class Card
        {
            public string id, icon;
            public bool gems;
            public Text level, price;
            public Image[] pips;
            public GlossyButton btn;
            public GameObject coinIcon;
        }

        LocText levelText;
        Text tapText;
        GameObject dailyDot, calDot, questDot;
        Text offerTimer, calTimer;
        GameObject offerBtn, offerTimerBox, calBtn, calTimerBox;
        ProgressBar chestBar;
        Text chestCount;
        GameObject chestOpen, chestBarObj;
        Card[] cards;
        Card rocket;
        float t, tick;

        protected override void Build()
        {
            HomeUpgrades.HookEvents();
            Quests.HookEvents();

            // whole-screen tap = play (sits behind every other button)
            var tap = UIB.Img(Rt, "TapPlay", UISprites.Solid(), new Color(0, 0, 0, 0), true);
            UIB.Stretch(tap.rectTransform);
            tap.transform.SetAsFirstSibling();
            var tb = tap.gameObject.AddComponent<Button>();
            tb.transition = Selectable.Transition.None;
            tb.onClick.AddListener(() => { GlossyButton.RaiseClick(); ui.Show<MapScreen>(); });

            // top bar
            var coins = CounterPill.Create(Safe, "Coins", "coin", 320, 96, true);
            UIB.At(coins.GetComponent<RectTransform>(), 0f, 1f, 70, -24, 320, 96);
            UIB.MirrorIfRtl(coins.GetComponent<RectTransform>());
            var gems = CounterPill.Create(Safe, "Gems", "gem", 280, 96, true);
            UIB.At(gems.GetComponent<RectTransform>(), 0f, 1f, 430, -24, 280, 96);
            UIB.MirrorIfRtl(gems.GetComponent<RectTransform>());
            var set = GlossyButton.Create(Safe, "Settings", BtnColor.Gray, null, 110, 110, 40, "gear", () => ui.OpenPopup<SettingsPopup>(), false);
            UIB.At(set.GetComponent<RectTransform>(), 1f, 1f, -20, -16, 110, 110);
            UIB.MirrorIfRtl(set.GetComponent<RectTransform>());

            // level title + chest bar
            levelText = UIB.LText(Safe, "Level", "home.level", 96, new Color(0.93f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter, true, 1);
            UIB.At(levelText.GetComponent<RectTransform>(), 0.5f, 1f, 0, -150, 700, 120);
            BuildChest();

            // left column
            Side("Shop", BtnColor.Orange, "home.shop", "shop", 375, () => ui.Show<ShopScreen>());
            Side("Garage", BtnColor.Blue, "home.garage", "garage", 125, () => ui.Show<GarageScreen>());
            var dg = Side("Daily", BtnColor.Purple, "home.daily", "daily", -125, () => ui.OpenPopup<DailyPopup>());
            dailyDot = Dot(dg.transform);
            var qb = Side("Quests", BtnColor.Green, "quests.short", "check", -375, () => ui.OpenPopup<QuestsPopup>());
            questDot = Dot(qb.transform);

            // right column: events
            var off = Event("Offer", BtnColor.Orange, "offer.short", "cat", 360, () => ui.OpenPopup<OfferPopup>(), out offerTimer, out offerTimerBox, new Color(0.45f, 0.3f, 0.8f, 1f));
            offerBtn = off.gameObject; off.Pulse = true;
            var cal = Event("Calendar", BtnColor.Green, "cal.short", "calendar", 60, () => ui.OpenPopup<CalendarPopup>(), out calTimer, out calTimerBox, new Color(0.85f, 0.25f, 0.25f, 1f));
            calBtn = cal.gameObject;
            calDot = Dot(cal.transform);

            // rocket card (right, lower)
            rocket = new Card { id = HomeUpgrades.Rocket, icon = "rocket", gems = true };
            BuildRocket();

            // bottom cards
            cards = new Card[3];
            cards[0] = new Card { id = HomeUpgrades.Glide, icon = "snow" };
            cards[1] = new Card { id = HomeUpgrades.Power, icon = "bolt" };
            cards[2] = new Card { id = HomeUpgrades.Income, icon = "coin" };
            string[] keys = { "up.glide", "up.power", "up.income" };
            BtnColor[] cols = { BtnColor.Red, BtnColor.Blue, BtnColor.Orange };
            for (int i = 0; i < 3; i++) BuildCard(cards[i], keys[i], cols[i], -330f + i * 330f);

            tapText = UIB.Txt(Safe, "Tap", "", 72, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(tapText.rectTransform, 0.5f, 0f, 0, 590, 900, 100);
            Refresh();
        }

        GlossyButton Side(string name, BtnColor col, string key, string icon, float y, System.Action act)
        {
            var b = GlossyButton.Create(Safe, name, col, key, 190, 210, 32, icon, act, true);
            UIB.At(b.GetComponent<RectTransform>(), 0f, 0.5f, 24, y, 190, 210);
            UIB.MirrorIfRtl(b.GetComponent<RectTransform>());
            return b;
        }

        GlossyButton Event(string name, BtnColor col, string key, string icon, float y, System.Action act, out Text timer, out GameObject box, Color timerCol)
        {
            var b = GlossyButton.Create(Safe, name, col, key, 190, 210, 32, icon, act, true);
            UIB.At(b.GetComponent<RectTransform>(), 1f, 0.5f, -24, y, 190, 210);
            UIB.MirrorIfRtl(b.GetComponent<RectTransform>());
            var bx = UIB.Img(Safe, name + "Timer", UISprites.Pill(null, timerCol, UIC.Shade(timerCol, 0.8f), UIC.Navy), Color.white, false);
            UIB.At(bx.rectTransform, 1f, 0.5f, -24, y - 236, 190, 56);
            UIB.MirrorIfRtl(bx.rectTransform);
            timer = UIB.Txt(bx.transform, "T", "", 32, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(timer.rectTransform);
            box = bx.gameObject;
            return b;
        }

        GameObject Dot(Transform parent)
        {
            var d = UIB.Img(parent, "Dot", UISprites.FlatCircle(UIC.Red), Color.white, false);
            UIB.At(d.rectTransform, 1f, 1f, 14, 14, 54, 54);
            return d.gameObject;
        }

        void BuildChest()
        {
            var bg = UIB.Img(Safe, "Chest", UISprites.Pill(null, new Color(1f, 0.85f, 0.3f, 1f), new Color(0.95f, 0.65f, 0.1f, 1f), UIC.Navy), Color.white, false);
            UIB.At(bg.rectTransform, 0.5f, 1f, 0, -300, 600, 110);
            var ic = UIIcons.Make("chest", bg.transform, 120);
            UIB.At(ic, 0f, 0.5f, 10, 6, 120, 120);
            chestBar = ProgressBar.Create(bg.transform, "Bar", 400, 60, UIC.Green);
            UIB.At(chestBar.GetComponent<RectTransform>(), 1f, 0.5f, -26, 0, 400, 60);
            chestBarObj = chestBar.gameObject;
            chestCount = UIB.Txt(chestBar.transform, "C", "", 38, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(chestCount.rectTransform);
            var ob = GlossyButton.Create(bg.transform, "Open", BtnColor.Green, "chest.open", 400, 84, 48, null, OpenChest, false);
            UIB.At(ob.GetComponent<RectTransform>(), 1f, 0.5f, -26, 0, 400, 84);
            ob.Pulse = true;
            chestOpen = ob.gameObject;
        }

        void OpenChest()
        {
            if (HomeUpgrades.ChestReady) ui.OpenPopup<ChestPopup>();
        }

        void BuildRocket()
        {
            var p = UIB.Img(Safe, "Rocket", UISprites.Rounded(null, new Color(0.3f, 0.5f, 0.8f, 1f), new Color(0.2f, 0.38f, 0.65f, 1f), UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 1f, 0.5f, -24, -330, 190, 300);
            UIB.MirrorIfRtl(p.rectTransform);
            var art = UIB.Img(p.transform, "Art", UISprites.Rounded(null, new Color(0.85f, 0.93f, 1f, 1f), new Color(0.7f, 0.84f, 0.98f, 1f), UIC.Navy), Color.white, false);
            UIB.At(art.rectTransform, 0.5f, 1f, 0, -10, 160, 150);
            var ic = UIIcons.Make("rocket", art.transform, 110);
            UIB.At(ic, 0.5f, 0.5f, 0, 0, 110, 110);
            rocket.level = Badge(p.transform);
            var title = UIB.LText(p.transform, "T", "up.rocket", 30, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(title.GetComponent<RectTransform>(), 0.5f, 1f, 0, -166, 180, 40);
            rocket.btn = GlossyButton.Create(p.transform, "Up", BtnColor.Blue, null, 170, 78, 30, null, () => Buy(rocket), false);
            UIB.At(rocket.btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 10, 170, 78);
            rocket.price = UIB.Txt(rocket.btn.transform, "P", "", 36, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(rocket.price.rectTransform);
            rocket.price.rectTransform.offsetMin = new Vector2(46, 0);
            var gi = UIIcons.Make("gem", rocket.btn.transform, 52);
            UIB.At(gi, 0f, 0.5f, 14, 0, 52, 52);
        }

        Text Badge(Transform parent)
        {
            var b = UIB.Img(parent, "Badge", UISprites.FlatCircle(new Color(0.12f, 0.16f, 0.25f, 1f)), Color.white, false);
            UIB.At(b.rectTransform, 1f, 1f, 8, 8, 64, 64);
            var t = UIB.Txt(b.transform, "L", "0", 38, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(t.rectTransform);
            return t;
        }

        void BuildCard(Card c, string key, BtnColor col, float x)
        {
            var p = UIB.Img(Safe, "Card" + c.id, UISprites.Rounded(null, new Color(0.32f, 0.5f, 0.78f, 1f), new Color(0.22f, 0.38f, 0.64f, 1f), UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 0f, x, 50, 310, 450);
            var title = UIB.LText(p.transform, "T", key, 40, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(title.GetComponent<RectTransform>(), 0.5f, 1f, -18, -10, 240, 56);
            c.level = Badge(p.transform);
            var art = UIB.Img(p.transform, "Art", UISprites.Rounded(null, new Color(0.9f, 0.96f, 1f, 1f), new Color(0.75f, 0.88f, 1f, 1f), UIC.Navy), Color.white, false);
            UIB.At(art.rectTransform, 0.5f, 1f, 0, -70, 270, 190);
            var ic = UIIcons.Make(c.icon, art.transform, 130);
            UIB.At(ic, 0.5f, 0.5f, 0, 0, 130, 130);
            c.pips = new Image[HomeUpgrades.Max];
            float pw = 56f, pg = 8f, total = HomeUpgrades.Max * pw + (HomeUpgrades.Max - 1) * pg;
            for (int i = 0; i < HomeUpgrades.Max; i++)
            {
                var pip = UIB.Img(p.transform, "Pip" + i, UISprites.Flat(UIC.Gray), Color.white, false);
                UIB.At(pip.rectTransform, 0.5f, 0f, -total * 0.5f + pw * 0.5f + i * (pw + pg), 120, pw, 38);
                c.pips[i] = pip;
            }
            c.btn = GlossyButton.Create(p.transform, "Up", col, null, 270, 96, 40, null, () => Buy(c), false);
            UIB.At(c.btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 14, 270, 96);
            c.price = UIB.Txt(c.btn.transform, "P", "", 44, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(c.price.rectTransform);
            c.price.rectTransform.offsetMin = new Vector2(60, 0);
            var ci = UIIcons.Make("coin", c.btn.transform, 60);
            UIB.At(ci, 0f, 0.5f, 22, 0, 60, 60);
            c.coinIcon = ci.gameObject;
        }

        void Buy(Card c)
        {
            bool ok = c.gems ? HomeUpgrades.BuyRocket() : HomeUpgrades.BuyCoin(c.id);
            if (ok) Sfx.Play("reward");
            else if (c.gems ? HomeUpgrades.RocketCost > 0 : HomeUpgrades.CoinCost(c.id) > 0) ui.Toast(Services.T(c.gems ? "shop.not_enough_gems" : "shop.not_enough_coins"));
            Refresh();
        }

        void Fill(Card c)
        {
            int lv = HomeUpgrades.Level(c.id);
            c.level.text = lv.ToString();
            Color on = c.id == HomeUpgrades.Glide ? UIC.Red : c.id == HomeUpgrades.Power ? UIC.Blue : c.id == HomeUpgrades.Income ? UIC.Gold : new Color(0.4f, 0.8f, 1f, 1f);
            if (c.pips != null)
                for (int i = 0; i < c.pips.Length; i++) c.pips[i].color = i < lv ? Color.white : new Color(1f, 1f, 1f, 1f);
            if (c.pips != null)
                for (int i = 0; i < c.pips.Length; i++) c.pips[i].sprite = UISprites.Flat(i < lv ? on : UIC.Gray);
            int cost = c.gems ? HomeUpgrades.RocketCost : HomeUpgrades.CoinCost(c.id);
            bool max = cost < 0;
            c.price.text = max ? Services.T("up.max") : cost.ToString();
            c.price.rectTransform.offsetMin = new Vector2(max ? 0 : (c.gems ? 46 : 60), 0);
            if (c.coinIcon != null) c.coinIcon.SetActive(!max);
            c.btn.Interactable = !max;
        }

        public override void Refresh()
        {
            if (levelText != null) levelText.SetKey("home.level", UIData.Highest + 1);
            if (tapText != null) tapText.text = Services.T("home.tap");
            if (cards == null) return;
            for (int i = 0; i < cards.Length; i++) Fill(cards[i]);
            Fill(rocket);
            bool ready = HomeUpgrades.ChestReady;
            chestOpen.SetActive(ready);
            chestBarObj.SetActive(!ready);
            chestBar.Value = HomeUpgrades.ChestProgress / (float)HomeUpgrades.ChestNeeded;
            chestCount.text = HomeUpgrades.ChestProgress + "/" + HomeUpgrades.ChestNeeded;
            Events();
        }

        void Events()
        {
            bool o = OfferPopup.Available;
            offerBtn.SetActive(o); offerTimerBox.SetActive(o);
            bool c = CalendarData.Active;
            calBtn.SetActive(c); calTimerBox.SetActive(c);
            if (o) offerTimer.text = CalendarData.TimeText(OfferPopup.SecondsLeft());
            if (c) calTimer.text = CalendarData.TimeText(CalendarData.SecondsLeft());
            calDot.SetActive(c && CalendarData.TodayUnopened());
        }

        static bool offerShownThisSession;
        public override void OnShow()
        {
            Refresh();
            if (!offerShownThisSession && UIData.Highest >= 1 && OfferPopup.Available)
            {
                offerShownThisSession = true;
                ui.OpenPopup<OfferPopup>();
            }
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (tapText != null)
            {
                float s = 1f + 0.06f * Mathf.Sin(t * 4f);
                tapText.transform.localScale = new Vector3(s, s, 1f);
            }
            bool can = ServicesExt.Daily != null && ServicesExt.Daily.CanClaim;
            if (dailyDot != null)
            {
                if (dailyDot.activeSelf != can) dailyDot.SetActive(can);
                if (can) { float s = 1f + 0.15f * Mathf.Sin(t * 6f); dailyDot.transform.localScale = new Vector3(s, s, 1f); }
            }
            if (questDot != null)
            {
                bool qc = Quests.AnyClaimable;
                if (questDot.activeSelf != qc) questDot.SetActive(qc);
                if (qc) { float s = 1f + 0.15f * Mathf.Sin(t * 6f); questDot.transform.localScale = new Vector3(s, s, 1f); }
            }
            tick += Time.unscaledDeltaTime;
            if (tick > 0.5f && cards != null) { tick = 0f; Refresh(); }
        }
    }
}
