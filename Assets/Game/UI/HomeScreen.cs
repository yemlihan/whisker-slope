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
            public Image tray;
            public GameObject fallback;
            public string trayId;
            public LocText fx;
        }

        LocText levelText;
        Text tapText;
        GameObject dailyDot, calDot, questDot, weeklyDot;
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
            var coins = CounterPill.Create(Safe, "Coins", "coin", 230, 68, true);
            UIB.At(coins.GetComponent<RectTransform>(), 0f, 1f, 60, -34, 230, 68);
            UIB.MirrorIfRtl(coins.GetComponent<RectTransform>());
            var gems = CounterPill.Create(Safe, "Gems", "gem", 210, 68, true);
            UIB.At(gems.GetComponent<RectTransform>(), 0f, 1f, 330, -34, 210, 68);
            UIB.MirrorIfRtl(gems.GetComponent<RectTransform>());
            GlossyButton.Attach(coins.GetComponent<Image>(), () => { ShopScreen.PendingTab = 1; ui.Show<ShopScreen>(); });
            GlossyButton.Attach(gems.GetComponent<Image>(), () => { ShopScreen.PendingTab = 0; ui.Show<ShopScreen>(); });
            var ring = UIB.Img(Safe, "Settings", UISprites.FlatCircle(Color.white), new Color(1f, 1f, 1f, 0.55f), true);
            UIB.At(ring.rectTransform, 1f, 1f, -28, -30, 80, 80);
            UIB.MirrorIfRtl(ring.rectTransform);
            GlossyButton.Attach(ring, () => ui.OpenPopup<SettingsPopup>());
            var gin = UIB.Img(ring.transform, "In", UISprites.FlatCircle(new Color(0.1f, 0.14f, 0.22f, 1f)), new Color(1f, 1f, 1f, 0.9f), false);
            UIB.At(gin.rectTransform, 0.5f, 0.5f, 0, 0, 70, 70);
            var gic = UIIcons.Make("gear", gin.transform, 52);
            UIB.At(gic, 0.5f, 0.5f, 0, 0, 52, 52);

            // level title + chest bar
            levelText = UIB.LText(Safe, "Level", "home.level", UIType.H2, new Color(1f, 0.97f, 0.88f, 1f), TextAnchor.MiddleCenter, true, 1);
            UIB.At(levelText.GetComponent<RectTransform>(), 0.5f, 1f, 0, -128, 700, 90);

            BuildChest();

            // left column
            Side("Shop", BtnColor.Orange, null, "shop", 285, () => ui.Show<ShopScreen>());
            Side("Garage", BtnColor.Blue, null, "garage", 95, () => ui.Show<GarageScreen>());
            var dg = Side("Daily", BtnColor.Purple, null, "daily", -95, () => ui.OpenPopup<DailyPopup>());
            dailyDot = Dot(dg.transform);
            var qb = Side("Quests", BtnColor.Green, null, "check", -285, () => ui.OpenPopup<QuestsPopup>());
            questDot = Dot(qb.transform);
            var wb = Side("Weekly", BtnColor.Purple, null, "flag", -475, () => ui.OpenPopup<WeeklyPopup>());
            weeklyDot = Dot(wb.transform);

            // right column: events
            var off = Event("Offer", BtnColor.Orange, "offer.short", "cat", 340, () => ui.OpenPopup<OfferPopup>(), out offerTimer, out offerTimerBox, new Color(0.45f, 0.3f, 0.8f, 1f));
            offerBtn = off.gameObject; off.Pulse = true;
            var cal = Event("Calendar", BtnColor.Green, null, "calendar", 100, () => ui.OpenPopup<CalendarPopup>(), out calTimer, out calTimerBox, new Color(0.85f, 0.25f, 0.25f, 1f));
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
            for (int i = 0; i < 3; i++) BuildCard(cards[i], keys[i], cols[i], -316f + i * 316f);

            tapText = UIB.Txt(Safe, "Tap", "", UIType.H2, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(tapText.rectTransform, 0.5f, 0f, 0, 470, 600, 80);
            Refresh();
        }

        GlossyButton Side(string name, BtnColor col, string key, string icon, float y, System.Action act)
        {
            var b = GlossyButton.Create(Safe, name, col, key, 130, 130, UIType.Label, icon, act, true);
            UIB.At(b.GetComponent<RectTransform>(), 0f, 0.5f, 24, y, 130, 130);
            UIB.MirrorIfRtl(b.GetComponent<RectTransform>());
            return b;
        }

        GlossyButton Event(string name, BtnColor col, string key, string icon, float y, System.Action act, out Text timer, out GameObject box, Color timerCol)
        {
            float eh = key == null ? 130f : 170f;
            var b = GlossyButton.Create(Safe, name, col, key, key == null ? 130f : 150f, eh, UIType.Label, icon, act, true);
            UIB.At(b.GetComponent<RectTransform>(), 1f, 0.5f, key == null ? -34f : -24f, y, key == null ? 130f : 150f, eh);
            UIB.MirrorIfRtl(b.GetComponent<RectTransform>());
            var bx = UIB.Img(Safe, name + "Timer", UISprites.Soft("stm_" + ColorUtility.ToHtmlStringRGB(timerCol), 24, timerCol, true), Color.white, false);
            UIB.At(bx.rectTransform, 1f, 0.5f, -24, y - 118, 150, 50);
            UIB.MirrorIfRtl(bx.rectTransform);
            timer = UIB.Txt(bx.transform, "T", "", UIType.Small, Color.white, TextAnchor.MiddleCenter, true);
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
            var bg = UIB.Img(Safe, "Chest", UISprites.Soft("schest", 40, new Color(1f, 0.78f, 0.22f, 1f), true), Color.white, false);
            UIB.At(bg.rectTransform, 0.5f, 1f, 0, -235, 600, 110);
            var ic = UIIcons.Make("chest", bg.transform, 120);
            UIB.At(ic, 0f, 0.5f, 10, 6, 120, 120);
            chestBar = ProgressBar.Create(bg.transform, "Bar", 400, 60, UIC.Green);
            UIB.At(chestBar.GetComponent<RectTransform>(), 1f, 0.5f, -26, 0, 400, 60);
            chestBarObj = chestBar.gameObject;
            chestCount = UIB.Txt(chestBar.transform, "C", "", UIType.ButtonSmall, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(chestCount.rectTransform);
            var ob = GlossyButton.Create(bg.transform, "Open", BtnColor.Green, "chest.open", 400, 84, UIType.Button, null, OpenChest, false);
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
            UIB.At(p.rectTransform, 1f, 0.5f, -24, -250, 150, 270);
            UIB.MirrorIfRtl(p.rectTransform);
            var art = UIB.Img(p.transform, "Art", UISprites.Rounded(null, new Color(0.85f, 0.93f, 1f, 1f), new Color(0.7f, 0.84f, 0.98f, 1f), UIC.Navy), Color.white, false);
            UIB.At(art.rectTransform, 0.5f, 1f, 0, -44, 130, 110);
            var ic = UIIcons.Make("rocket", art.transform, 84);
            UIB.At(ic, 0.5f, 0.5f, 0, 0, 84, 84);
            rocket.level = Badge(p.transform);
            var title = UIB.LText(p.transform, "T", "up.rocket", UIType.Label, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(title.GetComponent<RectTransform>(), 0.5f, 1f, -16, -6, 90, 38);
            var rfx = UIB.LText(p.transform, "Fx", "up.rocket.fx", UIType.Small, new Color(0.9f, 0.96f, 1f, 1f), TextAnchor.MiddleCenter, true, 0);
            UIB.At(rfx.GetComponent<RectTransform>(), 0.5f, 1f, 0, -150, 140, 70);
            rocket.btn = GlossyButton.Create(p.transform, "Up", BtnColor.Blue, null, 134, 70, UIType.ButtonSmall, null, () => Buy(rocket), false);
            UIB.At(rocket.btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 10, 134, 70);
            rocket.price = UIB.Txt(rocket.btn.transform, "P", "", UIType.ButtonSmall, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(rocket.price.rectTransform);
            rocket.price.rectTransform.offsetMin = new Vector2(46, 0);
            var gi = UIIcons.Make("gem", rocket.btn.transform, 44);
            UIB.At(gi, 0f, 0.5f, 10, 0, 44, 44);
            rocket.coinIcon = gi.gameObject;
        }

        Text Badge(Transform parent)
        {
            var b = UIB.Img(parent, "Badge", UISprites.FlatCircle(new Color(0.12f, 0.16f, 0.25f, 1f)), Color.white, false);
            UIB.At(b.rectTransform, 1f, 1f, 8, 8, 60, 60);
            var t = UIB.Txt(b.transform, "L", "0", UIType.Label, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(t.rectTransform);
            return t;
        }

        void BuildCard(Card c, string key, BtnColor col, float x)
        {
            var p = UIB.Img(Safe, "Card" + c.id, UISprites.Rounded(null, new Color(0.32f, 0.5f, 0.78f, 1f), new Color(0.22f, 0.38f, 0.64f, 1f), UIC.Navy), Color.white, false);
            UIB.At(p.rectTransform, 0.5f, 0f, x, 40, 300, 400);
            var title = UIB.LText(p.transform, "T", key, UIType.Label, Color.white, TextAnchor.MiddleCenter, true);
            UIB.At(title.GetComponent<RectTransform>(), 0.5f, 1f, -22, -10, 220, 44);
            c.level = Badge(p.transform);
            var art = UIB.Img(p.transform, "Art", UISprites.Rounded(null, new Color(0.9f, 0.96f, 1f, 1f), new Color(0.75f, 0.88f, 1f, 1f), UIC.Navy), Color.white, false);
            UIB.At(art.rectTransform, 0.5f, 1f, 0, -62, 270, 160);
            var ic = UIIcons.Make(c.icon, art.transform, 110);
            UIB.At(ic, 0.5f, 0.5f, 0, 0, 110, 110);
            c.fallback = ic.gameObject;
            c.tray = UIB.Img(art.transform, "Tray", null, Color.white, false);
            c.tray.preserveAspect = true;
            UIB.At(c.tray.rectTransform, 0.5f, 0.5f, 0, 0, 230, 140);
            c.tray.enabled = false;
            var sb = UIB.Img(art.transform, "Stat", UISprites.FlatCircle(new Color(0.12f, 0.16f, 0.25f, 1f)), Color.white, false);
            UIB.At(sb.rectTransform, 0f, 0f, 8, 8, 56, 56);
            var si = UIIcons.Make(c.icon, sb.transform, 36);
            UIB.At(si, 0.5f, 0.5f, 0, 0, 36, 36);
            c.fx = UIB.LText(p.transform, "Fx", key + ".fx", UIType.Small, new Color(0.85f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter, true, 0);
            UIB.At(c.fx.GetComponent<RectTransform>(), 0.5f, 1f, 0, -228, 280, 40);
            c.pips = new Image[HomeUpgrades.Max];
            float pw = 30f, pg = 14f, total = HomeUpgrades.Max * pw + (HomeUpgrades.Max - 1) * pg;
            for (int i = 0; i < HomeUpgrades.Max; i++)
            {
                var pip = UIB.Img(p.transform, "Pip" + i, UISprites.FlatCircle(UIC.Gray), Color.white, false);
                UIB.At(pip.rectTransform, 0.5f, 0f, -total * 0.5f + pw * 0.5f + i * (pw + pg), 104, pw, pw);
                c.pips[i] = pip;
            }
            c.btn = GlossyButton.Create(p.transform, "Up", col, null, 270, 80, UIType.ButtonSmall, null, () => Buy(c), false);
            UIB.At(c.btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 14, 270, 80);
            c.price = UIB.Txt(c.btn.transform, "P", "", UIType.ButtonSmall, Color.white, TextAnchor.MiddleCenter, true);
            UIB.Stretch(c.price.rectTransform);
            c.price.rectTransform.offsetMin = new Vector2(64, 0);
            var ci = UIIcons.Make("coin", c.btn.transform, 48);
            UIB.At(ci, 0f, 0.5f, 22, 0, 48, 48);
            c.coinIcon = ci.gameObject;
        }

        static string TraySprite(string trayId)
        {
            switch (trayId)
            {
                case "tray_skate": return "icon_tray_skate";
                case "tray_carpet": return "icon_tray_carpet";
                case "tray_pizza": return "icon_tray_red";
                default: return "icon_tray_blue";
            }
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
                for (int i = 0; i < c.pips.Length; i++) c.pips[i].sprite = UISprites.FlatCircle(i < lv ? on : UIC.Gray);
            if (!c.gems)
            {
                var inv = ServicesExt.Inventory;
                string tid = inv != null ? inv.EquippedTray : "tray_silver";
                if (c.trayId != tid || c.tray.sprite == null)
                {
                    c.trayId = tid;
                    var sp = Resources.Load<Sprite>("UI/" + TraySprite(tid));
                    c.tray.sprite = sp;
                    c.tray.enabled = sp != null;
                    c.fallback.SetActive(sp == null);
                }
                int per = c.id == HomeUpgrades.Glide ? 5 : c.id == HomeUpgrades.Power ? 6 : 15;
                c.fx.SetKey(c.id == HomeUpgrades.Glide ? "up.glide.fx" : c.id == HomeUpgrades.Power ? "up.power.fx" : "up.income.fx", Mathf.Min(lv + 1, HomeUpgrades.Max) * per);
            }
            int cost = c.gems ? HomeUpgrades.RocketCost : HomeUpgrades.CoinCost(c.id);
            bool max = cost < 0;
            c.price.text = max ? Services.T("up.max") : cost.ToString();
            c.price.rectTransform.offsetMin = new Vector2(max ? 0 : (c.gems ? 46 : 64), 0);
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

        float adTick;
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
            if (weeklyDot != null)
            {
                bool wc = WeeklyAlbum.AnyClaimable;
                if (weeklyDot.activeSelf != wc) weeklyDot.SetActive(wc);
                if (wc) { float s = 1f + 0.15f * Mathf.Sin(t * 6f); weeklyDot.transform.localScale = new Vector3(s, s, 1f); }
            }
            adTick += Time.unscaledDeltaTime;
            if (adTick > 5f) { adTick = 0f; if (Services.Ads != null && !ui.InTransition && !ui.HasPopup<OfferPopup>()) Services.Ads.MaybeShowInterstitial("home", null); }   // timed break while idle on the menu
            tick += Time.unscaledDeltaTime;
            if (tick > 0.5f && cards != null) { tick = 0f; Refresh(); }
        }
    }
}
