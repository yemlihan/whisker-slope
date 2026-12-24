// Whisker Slope - Shop and Garage screens.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WhiskerSlope.Core;

namespace WhiskerSlope.UI
{
    internal static class CardKit
    {
        public static ScrollRect GridScroll(Transform parent, float top, float bottom, out RectTransform content)
        {
            var sr = UIB.Scroll(parent, "Grid", true);
            var rt = sr.GetComponent<RectTransform>();
            UIB.Stretch(rt);
            rt.offsetMin = new Vector2(0, bottom);
            rt.offsetMax = new Vector2(0, -top);
            content = sr.content;
            var g = content.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(450, 560);
            g.spacing = new Vector2(30, 34);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            g.childAlignment = TextAnchor.UpperCenter;
            g.padding = new RectOffset(30, 30, 20, 80);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            return sr;
        }

        public static void Clear(RectTransform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
        }

        /// Soft round backdrop behind an item/product icon (top-centered).
        public static void IconDisc(Transform card, float topOffset, float size, Color tint)
        {
            var d = UIB.Img(card, "IconDisc", UISprites.FlatCircle(tint), Color.white, false);
            UIB.At(d.rectTransform, 0.5f, 1f, 0, topOffset, size, size);
            d.rectTransform.SetAsFirstSibling();
        }

        public static Image Card(Transform parent, string name, bool highlight, bool locked = false)
        {
            Color b = highlight ? new Color(1f, 0.93f, 0.62f, 1f) : (locked ? new Color(0.8f, 0.85f, 0.92f, 1f) : UIC.Cream);
            var im = UIB.Img(parent, name, UISprites.Rounded(null, UIC.Lighten(b, 0.2f), UIC.Shade(b, 0.94f), highlight ? UIC.Orange : UIC.Navy), Color.white, true);
            return im;
        }

        public static Color ItemColor(string id)
        {
            switch (id)
            {
                case "tray_silver": return new Color(0.78f, 0.82f, 0.88f, 1f);
                case "tray_skate": return UIC.Blue;
                case "tray_carpet": return UIC.Red;
                case "tray_pizza": return UIC.Gold;
                case "cos_chef": return Color.white;
                case "cos_sunglasses": return new Color(0.15f, 0.15f, 0.2f, 1f);
                case "cos_scarf_blue": return UIC.Blue;
                default: return UIC.Gray;
            }
        }

        public static RectTransform ItemIcon(string id, Transform parent, float size)
        {
            var root = UIB.Rect("itemIcon", parent);
            root.sizeDelta = new Vector2(size, size);
            Color c = ItemColor(id);
            if (id.StartsWith("tray_"))
            {
                string art = id == "tray_silver" ? "icon_tray_blue" : id == "tray_skate" ? "icon_tray_skate" : id == "tray_carpet" ? "icon_tray_carpet" : "icon_tray_red";
                Sprite sp = Resources.Load<Sprite>("UI/" + art);
                if (sp != null)
                {
                    var im = UIB.Img(root, "trayArt", sp, Color.white, false);
                    im.preserveAspect = true;
                    UIB.Stretch(im.rectTransform);
                }
                else
                {
                    UIIcons.Shp(root, UISprites.Flat(c), 0.5f, 0.4f, 0.95f, 0.26f, 0f, Color.white);
                    UIIcons.Shp(root, UISprites.FlatCircle(UIC.Navy), 0.2f, 0.2f, 0.18f, 0.18f, 0f, Color.white);
                    UIIcons.Shp(root, UISprites.FlatCircle(UIC.Navy), 0.8f, 0.2f, 0.18f, 0.18f, 0f, Color.white);
                    var cat = UIIcons.Make("cat", root, size * 0.5f);
                    cat.anchorMin = new Vector2(0.25f, 0.45f);
                    cat.anchorMax = new Vector2(0.75f, 0.95f);
                    cat.offsetMin = Vector2.zero;
                    cat.offsetMax = Vector2.zero;
                }
            }
            else if (Resources.Load<Sprite>("UI/icon_" + id) != null)
            {
                var im = UIB.Img(root, "costumeArt", Resources.Load<Sprite>("UI/icon_" + id), Color.white, false);
                im.preserveAspect = true;
                UIB.Stretch(im.rectTransform);
            }
            else
            {
                var cat = UIIcons.Make("cat", root, size);
                cat.anchorMin = Vector2.zero; cat.anchorMax = Vector2.one;
                cat.offsetMin = Vector2.zero; cat.offsetMax = Vector2.zero;
                Accessory(cat, id);
            }
            return root;
        }

        public static void Accessory(RectTransform catRoot, string id)
        {
            Color c = ItemColor(id);
            if (id == "cos_chef")
            {
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.5f, 0.97f, 0.5f, 0.3f, 0f, Color.white);
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.5f, 0.84f, 0.62f, 0.12f, 0f, Color.white);
            }
            else if (id == "cos_sunglasses")
            {
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.34f, 0.52f, 0.28f, 0.2f, 0f, Color.white);
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.66f, 0.52f, 0.28f, 0.2f, 0f, Color.white);
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.5f, 0.54f, 0.12f, 0.05f, 0f, Color.white);
            }
            else if (id == "cos_scarf_blue")
            {
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.5f, 0.14f, 0.7f, 0.14f, 0f, Color.white);
                UIIcons.Shp(catRoot, UISprites.Flat(c), 0.7f, 0.04f, 0.14f, 0.24f, 0f, Color.white);
            }
        }

        public static GlossyButton Tab(Transform parent, string name, string key, float x, float w, Action onClick)
        {
            var b = GlossyButton.Create(parent, name, BtnColor.Gray, key, w, 100, 30, null, onClick, false);
            return b;
        }
    }

    public class ShopScreen : ScreenBase
    {
        enum TabId { Gems = 0, Coins = 1, Packs = 2, Costumes = 3 }
        TabId tab = TabId.Gems;
        /// Set before Show<ShopScreen>() to open a given tab (0 gems, 1 coins).
        public static int PendingTab = -1;
        RectTransform content;
        readonly GlossyButton[] tabBtns = new GlossyButton[4];
        IInventory invHooked;

        protected override void Build()
        {
            UIB.GradientBg(Rt, new Color(0.72f, 0.9f, 1f, 1f), new Color(0.95f, 0.98f, 1f, 1f), 0.97f);

            var back = GlossyButton.Create(Safe, "Back", BtnColor.Blue, null, 120, 120, 40, "back", () => ui.Show<HomeScreen>(), false);
            UIB.At(back.GetComponent<RectTransform>(), 0f, 1f, 16, -20, 120, 120);
            UIB.MirrorIfRtl(back.GetComponent<RectTransform>());
            var head = UIB.Banner(Safe, "Header", "shop.title", 520, 130, UIC.Orange, 70);
            UIB.At(head.rectTransform, 0.5f, 1f, 30, -30, 520, 130);
            var coins = CounterPill.Create(Safe, "Coins", "coin", 300, 84, true);
            UIB.At(coins.GetComponent<RectTransform>(), 0f, 1f, 30, -170, 300, 84);
            var gems = CounterPill.Create(Safe, "Gems", "gem", 260, 84, true);
            UIB.At(gems.GetComponent<RectTransform>(), 0f, 1f, 350, -170, 260, 84);
            GlossyButton.Attach(coins.GetComponent<Image>(), () => { tab = TabId.Coins; Refresh(); });
            GlossyButton.Attach(gems.GetComponent<Image>(), () => { tab = TabId.Gems; Refresh(); });

            string[] keys = { "shop.tab_gems", "shop.tab_coins", "shop.tab_packs", "shop.tab_costumes" };
            float tw = 228f;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = CardKit.Tab(Safe, "Tab" + i, keys[i], 0, tw, () => { tab = (TabId)idx; Refresh(); });
                float x = (i - 1.5f) * (tw + 8f);
                UIB.At(b.GetComponent<RectTransform>(), 0.5f, 1f, x, -280, tw, 100);
                tabBtns[i] = b;
            }
            if (UIB.Rtl) for (int i = 0; i < 4; i++) UIB.MirrorIfRtl(tabBtns[i].GetComponent<RectTransform>());

            CardKit.GridScroll(Safe, 400, 20, out content);

            if (ServicesExt.Inventory != null) { invHooked = ServicesExt.Inventory; invHooked.OnChanged += Refresh; }
        }

        protected override void OnDestroy()
        {
            if (invHooked != null) invHooked.OnChanged -= Refresh;
            base.OnDestroy();
        }

        public override void OnShow() { if (PendingTab >= 0 && PendingTab < 4) { tab = (TabId)PendingTab; PendingTab = -1; } Refresh(); }
        public override void OnBack() { ui.Show<HomeScreen>(); }

        public override void Refresh()
        {
            if (content == null) return;
            for (int i = 0; i < 4; i++)
                tabBtns[i].SetSprite(UISprites.Button(i == (int)tab ? BtnColor.Orange : BtnColor.Gray));
            CardKit.Clear(content);
            switch (tab)
            {
                case TabId.Gems:
                    ProductCard(Products.GemsSmall, "gem", "50", "$0.99", false, false);
                    ProductCard(Products.GemsMedium, "gem", "110", "$1.99", false, false);
                    ProductCard(Products.GemsLarge, "gem", "250", "$4.99", false, false);
                    ProductCard(Products.GemsHuge, "gem", "600", "$9.99", false, false);
                    break;
                case TabId.Coins:
                    // TODO: amounts must match Economy.ProductGrants for these products.
                    ProductCard(Products.CoinsSmall, "coin", "2,000", "$0.99", false, false);
                    ProductCard(Products.CoinsLarge, "coin", "12,000", "$4.99", false, false);
                    GemToCoinCard(20, 1000);
                    GemToCoinCard(50, 3000);
                    GemToCoinCard(150, 10000);
                    break;
                case TabId.Packs:
                    bool starterOwned = ServicesExt.Inventory != null && ServicesExt.Inventory.Owns("tray_skate");
                    if (!starterOwned) ProductCard(Products.StarterPack, "daily", null, "$2.99", true, true);
                    if (!UIData.RemoveAds) ProductCard(Products.RemoveAds, "noads", null, "$4.99", false, false);
                    break;
                case TabId.Costumes:
                    CostumeCards();
                    break;
            }
        }

        /// Spend gems (bought with real money) on coins.
        void GemToCoinCard(int gemCost, int coins)
        {
            var c = CardKit.Card(content, "Card_gem2coin_" + coins, false);
            var rt = c.rectTransform;
            CardKit.IconDisc(rt, -36, 250, new Color(1f, 0.95f, 0.8f, 1f));
            var ic = UIIcons.Make("coin", rt, 190);
            UIB.At(ic, 0.5f, 1f, 0, -66, 190, 190);
            var t = UIB.Txt(rt, "Amount", coins.ToString("N0"), 84, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(t.rectTransform, 0.5f, 0f, 0, 170, 400, 100);
            int cost = gemCost, gain = coins;
            var btn = GlossyButton.Create(rt, "Buy", BtnColor.Orange, "generic.buy", 380, 120, 46, "gem", () =>
            {
                if (Services.Wallet != null && Services.Wallet.TrySpend(CurrencyType.Gem, cost, "gem2coin"))
                {
                    Services.Wallet.Add(CurrencyType.Coin, gain, "gem2coin");
                    ui.Toast(Services.T("shop.purchase_ok"));
                    Refresh();
                }
                else ui.Toast(Services.T("shop.not_enough_gems"));
            }, false);
            UIB.At(btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 24, 380, 120);
            btn.SetRaw(cost.ToString());
        }

        void ProductCard(string productId, string icon, string amount, string fallbackPrice, bool starter, bool highlight)
        {
            var c = CardKit.Card(content, "Card_" + productId, highlight);
            var rt = c.rectTransform;
            CardKit.IconDisc(rt, -36, 250, new Color(0.88f, 0.94f, 1f, 1f));
            var ic = UIIcons.Make(icon, rt, 190);
            UIB.At(ic, 0.5f, 1f, 0, -66, 190, 190);
            if (amount != null)
            {
                var t = UIB.Txt(rt, "Amount", amount, 84, UIC.Navy, TextAnchor.MiddleCenter, false);
                UIB.At(t.rectTransform, 0.5f, 0f, 0, 170, 400, 100);
            }
            else if (starter)
            {
                var t = UIB.LText(rt, "Name", "shop.starter_pack", 52, UIC.Navy, TextAnchor.MiddleCenter, false);
                UIB.At(t.GetComponent<RectTransform>(), 0.5f, 0f, 0, 232, 410, 52);
                var gi = UIIcons.Make("gem", rt, 56);
                UIB.At(gi, 0f, 0f, 40, 170, 56, 56);
                var gt = UIB.Txt(rt, "Gems", "500", 40, UIC.Navy, TextAnchor.MiddleLeft, false);
                UIB.At(gt.rectTransform, 0f, 0f, 100, 170, 90, 56);
                var ci = UIIcons.Make("coin", rt, 56);
                UIB.At(ci, 0.5f, 0f, 0, 170, 56, 56);
                var ct = UIB.Txt(rt, "Coins", "5,000", 40, UIC.Navy, TextAnchor.MiddleLeft, false);
                UIB.At(ct.rectTransform, 0.5f, 0f, 70, 170, 130, 56);
                var tr = CardKit.ItemIcon("tray_skate", rt, 80);
                UIB.At(tr, 1f, 0f, -20, 160, 80, 80);
            }
            else
            {
                var t = UIB.LText(rt, "Name", "shop.no_ads", 60, UIC.Navy, TextAnchor.MiddleCenter, false);
                UIB.At(t.GetComponent<RectTransform>(), 0.5f, 0f, 0, 180, 410, 80);
            }
            string price = fallbackPrice;
            if (Services.Iap != null) price = Services.Iap.GetLocalizedPrice(productId, fallbackPrice);
            string pid = productId;
            var btn = GlossyButton.Create(rt, "Buy", BtnColor.Green, "generic.buy", 380, 120, 50, null, () => Buy(pid), false);
            UIB.At(btn.GetComponent<RectTransform>(), 0.5f, 0f, 0, 24, 380, 120);
            btn.SetRaw(price);
            if (highlight)
            {
                var bd = UIB.Banner(rt, "Badge", "shop.best_value", 300, 70, UIC.Red, 34);
                UIB.At(bd.rectTransform, 0.5f, 1f, 0, 30, 300, 70);
                bd.rectTransform.localEulerAngles = new Vector3(0, 0, 0);
            }
        }

        void Buy(string productId)
        {
            if (Services.Iap == null) { ui.Toast(Services.T("shop.purchase_fail")); return; }
            Services.Iap.Purchase(productId, ok =>
            {
                if (UIRoot.Instance != null) UIRoot.Instance.Toast(Services.T(ok ? "shop.purchase_ok" : "shop.purchase_fail"));
                if (this != null) Refresh();
            });
        }

        void CostumeCards()
        {
            var inv = ServicesExt.Inventory;
            if (inv == null) return;
            for (int i = 0; i < inv.Items.Count; i++)
            {
                var def = inv.Items[i];
                if (def.type != ItemType.Costume) continue;
                var d = def;
                var c = CardKit.Card(content, "Card_" + d.id, false);
                var rt = c.rectTransform;
                CardKit.IconDisc(rt, -36, 250, new Color(0.88f, 0.94f, 1f, 1f));
                var ic = CardKit.ItemIcon(d.id, rt, 210);
                UIB.At(ic, 0.5f, 1f, 0, -56, 210, 210);
                var nm = UIB.LText(rt, "Name", d.nameKey, UIType.Body, UIC.Navy, TextAnchor.MiddleCenter, false);
                UIB.At(nm.GetComponent<RectTransform>(), 0.5f, 0f, 0, 170, 410, 70);
                if (inv.Owns(d.id))
                {
                    var ow = GlossyButton.Create(rt, "Owned", BtnColor.Gray, "generic.owned", 380, 120, 48, "check", null, false);
                    UIB.At(ow.GetComponent<RectTransform>(), 0.5f, 0f, 0, 24, 380, 120);
                    ow.Interactable = false;
                }
                else
                {
                    bool gems = d.gemPrice > 0;
                    int price = gems ? d.gemPrice : d.coinPrice;
                    var buy = GlossyButton.Create(rt, "Buy", BtnColor.Green, "generic.buy", 380, 120, 46, gems ? "gem" : "coin", () =>
                    {
                        if (ServicesExt.Inventory != null && ServicesExt.Inventory.TryBuy(d.id)) ui.Toast(Services.T("shop.purchase_ok"));
                        else ui.Toast(Services.T(gems ? "shop.not_enough_gems" : "shop.not_enough_coins"));
                    }, false);
                    UIB.At(buy.GetComponent<RectTransform>(), 0.5f, 0f, 0, 24, 380, 120);
                    buy.SetRaw(price.ToString());
                }
            }
        }
    }

    public class GarageScreen : ScreenBase
    {
        bool showCostumes;
        RectTransform content, previewRoot;
        GlossyButton tabTrays, tabCos;
        IInventory invHooked;
        Image trayBar;
        RectTransform catHolder;

        protected override void Build()
        {
            UIB.GradientBg(Rt, new Color(0.78f, 0.92f, 1f, 1f), new Color(0.96f, 0.98f, 1f, 1f), 0.98f);

            var back = GlossyButton.Create(Safe, "Back", BtnColor.Blue, null, 120, 120, 40, "back", () => ui.Show<HomeScreen>(), false);
            UIB.At(back.GetComponent<RectTransform>(), 0f, 1f, 16, -20, 120, 120);
            UIB.MirrorIfRtl(back.GetComponent<RectTransform>());
            var head = UIB.Banner(Safe, "Header", "garage.title", 520, 130, UIC.Blue, 70);
            UIB.At(head.rectTransform, 0.5f, 1f, 30, -30, 520, 130);

            previewRoot = UIB.Rect("Preview", Safe);
            UIB.At(previewRoot, 0.5f, 1f, 0, -190, 700, 430);
            var floor = UIB.Img(previewRoot, "Floor", UISprites.Soft("gfloor", 40, new Color(0.78f, 0.88f, 1f, 1f), true), Color.white, false);
            UIB.At(floor.rectTransform, 0.5f, 0f, 0, 10, 640, 84);
            trayBar = UIB.Img(previewRoot, "Tray", UISprites.Soft("gtray", 34, Color.white, true), UIC.Gray, false);
            UIB.At(trayBar.rectTransform, 0.5f, 0f, 0, 64, 500, 84);
            catHolder = UIB.Rect("Cat", previewRoot);
            UIB.At(catHolder, 0.5f, 0f, 0, 122, 270, 270);

            tabTrays = GlossyButton.Create(Safe, "TabTrays", BtnColor.Orange, "garage.trays", 330, 100, 40, null, () => { showCostumes = false; Refresh(); }, false);
            UIB.At(tabTrays.GetComponent<RectTransform>(), 0.5f, 1f, -180, -640, 330, 100);
            tabCos = GlossyButton.Create(Safe, "TabCos", BtnColor.Gray, "garage.costumes", 330, 100, 40, null, () => { showCostumes = true; Refresh(); }, false);
            UIB.At(tabCos.GetComponent<RectTransform>(), 0.5f, 1f, 180, -640, 330, 100);
            if (UIB.Rtl) { UIB.MirrorIfRtl(tabTrays.GetComponent<RectTransform>()); UIB.MirrorIfRtl(tabCos.GetComponent<RectTransform>()); }

            var sr = CardKit.GridScroll(Safe, 760, 20, out content);
            var g = content.GetComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(450, 640);

            if (ServicesExt.Inventory != null) { invHooked = ServicesExt.Inventory; invHooked.OnChanged += Refresh; }
        }

        protected override void OnDestroy()
        {
            if (invHooked != null) invHooked.OnChanged -= Refresh;
            base.OnDestroy();
        }

        public override void OnShow() { Refresh(); }
        public override void OnBack() { ui.Show<HomeScreen>(); }

        public override void Refresh()
        {
            if (content == null) return;
            var inv = ServicesExt.Inventory;
            tabTrays.SetSprite(UISprites.Button(showCostumes ? BtnColor.Gray : BtnColor.Orange));
            tabCos.SetSprite(UISprites.Button(showCostumes ? BtnColor.Orange : BtnColor.Gray));

            // preview
            for (int i = catHolder.childCount - 1; i >= 0; i--) Destroy(catHolder.GetChild(i).gameObject);
            string trayId = inv != null ? inv.EquippedTray : "tray_silver";
            string cosId = inv != null ? inv.EquippedCostume : "";
            trayBar.color = CardKit.ItemColor(trayId);
            var cat = UIIcons.Make("cat", catHolder, 300);
            UIB.At(cat, 0.5f, 0.5f, 0, 0, 270, 270);
            if (!string.IsNullOrEmpty(cosId)) CardKit.Accessory(cat, cosId);

            CardKit.Clear(content);
            if (inv == null) return;
            int highest = UIData.Highest;
            for (int i = 0; i < inv.Items.Count; i++)
            {
                var d = inv.Items[i];
                bool isTray = d.type == ItemType.Tray;
                if (isTray == showCostumes) continue;
                MakeCard(inv, d, highest);
            }
        }

        void MakeCard(IInventory inv, ShopItemDef d, int highest)
        {
            bool owned = inv.Owns(d.id);
            bool isTray = d.type == ItemType.Tray;
            bool equipped = isTray ? inv.EquippedTray == d.id : inv.EquippedCostume == d.id;
            bool locked = !owned && d.unlockLevel > 0 && highest < d.unlockLevel;
            var c = CardKit.Card(content, "Item_" + d.id, equipped, locked);
            var rt = c.rectTransform;
            var nm = UIB.LText(rt, "Name", d.nameKey, UIType.Label + 4, UIC.Navy, TextAnchor.MiddleCenter, false);
            UIB.At(nm.GetComponent<RectTransform>(), 0.5f, 1f, 0, -16, 410, 56);
            CardKit.IconDisc(rt, -80, 230, locked ? new Color(0.7f, 0.76f, 0.86f, 1f) : new Color(0.88f, 0.94f, 1f, 1f));
            var ic = CardKit.ItemIcon(d.id, rt, 190);
            UIB.At(ic, 0.5f, 1f, 0, -100, 190, 190);
            if (!isTray)
            {
                var fx = UIB.LText(rt, "Fx", d.id + ".fx", UIType.Small + 5, UIC.Navy, TextAnchor.MiddleCenter, false, 0);
                UIB.At(fx.GetComponent<RectTransform>(), 0.5f, 1f, 0, -300, 400, 60);
            }

            if (isTray && owned)
            {
                int ul = inv.UpgradeLevel(d.id);
                var st = UIB.LText(rt, "Stats", "garage.stat", UIType.Small + 4, UIC.Navy, TextAnchor.MiddleCenter, false, ul * 4, ul * 3, ul * 3);
                UIB.At(st.GetComponent<RectTransform>(), 0.5f, 1f, 0, -300, 410, 60);
            }

            string id = d.id;
            float y = 24f;
            if (!owned)
            {
                bool lockedByLevel = d.unlockLevel > 0 && highest < d.unlockLevel;
                if (lockedByLevel)
                {
                    var lk = UIIcons.Make("lock", rt, 90);
                    UIB.At(lk, 0.5f, 0f, -90, 40, 90, 90);
                    var lt = UIB.LText(rt, "Lv", "garage.level", 46, UIC.Navy, TextAnchor.MiddleLeft, false, d.unlockLevel + 1);
                    UIB.At(lt.GetComponent<RectTransform>(), 0.5f, 0f, 90, 50, 200, 70);
                }
                else
                {
                    bool gems = d.gemPrice > 0;
                    int price = gems ? d.gemPrice : d.coinPrice;
                    var buy = GlossyButton.Create(rt, "Buy", BtnColor.Green, "generic.buy", 380, 120, 46, gems ? "gem" : "coin", () =>
                    {
                        if (ServicesExt.Inventory != null && ServicesExt.Inventory.TryBuy(id)) ui.Toast(Services.T("shop.purchase_ok"));
                        else ui.Toast(Services.T(gems ? "shop.not_enough_gems" : "shop.not_enough_coins"));
                    }, false);
                    UIB.At(buy.GetComponent<RectTransform>(), 0.5f, 0f, 0, y, 380, 120);
                    buy.SetRaw(price.ToString());
                }
                return;
            }

            if (isTray)
            {
                int lvl = inv.UpgradeLevel(id);
                int cost = inv.UpgradeCost(id);
                for (int p = 0; p < 4; p++)
                {
                    var pip = UIB.Img(rt, "Pip" + p, UISprites.FlatCircle(p < lvl ? UIC.Gold : UIC.Gray), Color.white, false);
                    UIB.At(pip.rectTransform, 0.5f, 0f, (p - 1.5f) * 64f, 260, 44, 44);
                }
                if (cost < 0)
                {
                    var mx = UIB.LText(rt, "Max", "generic.max", 44, UIC.Orange, TextAnchor.MiddleCenter, true);
                    UIB.At(mx.GetComponent<RectTransform>(), 0.5f, 0f, 0, 152, 380, 56);
                }
                else
                {
                    var up = GlossyButton.Create(rt, "Upgrade", BtnColor.Orange, "generic.upgrade", 380, 90, 36, "coin", () =>
                    {
                        if (ServicesExt.Inventory == null || !ServicesExt.Inventory.TryUpgrade(id)) ui.Toast(Services.T("shop.not_enough_coins"));
                    }, false);
                    UIB.At(up.GetComponent<RectTransform>(), 0.5f, 0f, 0, 146, 380, 90);
                    var cl = UIB.Txt(up.transform, "Cost", cost.ToString(), 36, Color.white, TextAnchor.MiddleRight, true);
                    UIB.At(cl.rectTransform, 1f, 0.5f, -16, 0, 120, 60);
                }
            }

            if (equipped)
            {
                var eq = GlossyButton.Create(rt, "Equipped", BtnColor.Gray, "generic.equipped", 380, 100, 42, "check", () =>
                {
                    if (!isTray && ServicesExt.Inventory != null) ServicesExt.Inventory.Equip("");
                }, false);
                UIB.At(eq.GetComponent<RectTransform>(), 0.5f, 0f, 0, y, 380, 100);
                if (isTray) eq.Interactable = false;
            }
            else
            {
                var eq = GlossyButton.Create(rt, "Equip", BtnColor.Green, "generic.equip", 380, 100, 46, null, () =>
                {
                    if (ServicesExt.Inventory != null) ServicesExt.Inventory.Equip(id);
                }, false);
                UIB.At(eq.GetComponent<RectTransform>(), 0.5f, 0f, 0, y, 380, 100);
            }
        }
    }
}
