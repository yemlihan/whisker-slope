using System;
using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    public sealed class Inventory : IInventory
    {
        public static readonly int[] UpgradeCosts = { 400, 1000, 2400, 5500 };   // coins for level 1..4

        private readonly List<ShopItemDef> _items = new List<ShopItemDef>();
        public event Action OnChanged;

        public Inventory()
        {
            _items.Add(Def("tray_silver", ItemType.Tray, 0, 0, 0, true));
            _items.Add(Def("tray_skate", ItemType.Tray, 130, 0, 0, false));
            _items.Add(Def("tray_carpet", ItemType.Tray, 200, 0, 0, false));
            _items.Add(Def("tray_pizza", ItemType.Tray, 200, 0, 0, false));
            _items.Add(Def("cos_chef", ItemType.Costume, 0, 4000, 0, false));
            _items.Add(Def("cos_sunglasses", ItemType.Costume, 0, 5200, 0, false));
            _items.Add(Def("cos_scarf_blue", ItemType.Costume, 0, 3300, 0, false));
            _items.Add(Def("cos_goggles", ItemType.Costume, 0, 4600, 0, false));
            _items.Add(Def("cos_pirate", ItemType.Costume, 0, 6500, 0, false));
        }

        private static ShopItemDef Def(string id, ItemType type, int gems, int coins, int unlock, bool free)
        {
            ShopItemDef d = new ShopItemDef();
            d.id = id; d.type = type; d.nameKey = "item." + id;
            d.gemPrice = gems; d.coinPrice = coins; d.unlockLevel = unlock; d.free = free;
            return d;
        }

        public IReadOnlyList<ShopItemDef> Items { get { return _items; } }

        private ShopItemDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _items.Count; i++) if (_items[i].id == id) return _items[i];
            return null;
        }

        private static SaveData D { get { return Services.Save.Data; } }

        public bool Owns(string id)
        {
            ShopItemDef def = Find(id);
            if (def == null) return false;
            if (def.free) return true;
            return D.ownedItems.Contains(id);
        }

        public bool TryBuy(string id)
        {
            ShopItemDef def = Find(id);
            if (def == null || Owns(id)) return false;
            if (def.unlockLevel > 0 && D.highestUnlockedLevel < def.unlockLevel) return false;
            bool paid = false;
            if (def.gemPrice > 0 && Services.Wallet.TrySpend(CurrencyType.Gem, def.gemPrice, "buy_" + id)) paid = true;
            else if (def.coinPrice > 0 && Services.Wallet.TrySpend(CurrencyType.Coin, def.coinPrice, "buy_" + id)) paid = true;
            if (!paid) return false;
            D.ownedItems.Add(id);
            Services.Save.Save();
            Raise();
            return true;
        }

        public void Equip(string id)
        {
            if (id == "")
            {
                D.equippedCostume = "";
            }
            else
            {
                ShopItemDef def = Find(id);
                if (def == null || !Owns(id)) return;
                if (def.type == ItemType.Tray) D.equippedTray = id; else D.equippedCostume = id;
            }
            Services.Save.Save();
            Raise();
        }

        public string EquippedTray { get { return string.IsNullOrEmpty(D.equippedTray) ? "tray_silver" : D.equippedTray; } }
        public string EquippedCostume { get { return D.equippedCostume ?? ""; } }

        public int UpgradeLevel(string trayId)
        {
            List<UpgradeEntry> l = D.upgradeLevels;
            for (int i = 0; i < l.Count; i++) if (l[i].id == trayId) return Mathf.Clamp(l[i].level, 0, TrayStats.MaxUpgrade);
            return 0;
        }

        public int UpgradeCost(string trayId)
        {
            ShopItemDef def = Find(trayId);
            if (def == null || def.type != ItemType.Tray) return -1;
            int lv = UpgradeLevel(trayId);
            if (lv >= TrayStats.MaxUpgrade || lv >= UpgradeCosts.Length) return -1;
            return UpgradeCosts[lv];
        }

        public bool TryUpgrade(string trayId)
        {
            if (!Owns(trayId)) return false;
            int cost = UpgradeCost(trayId);
            if (cost < 0) return false;
            if (!Services.Wallet.TrySpend(CurrencyType.Coin, cost, "upgrade_" + trayId)) return false;
            List<UpgradeEntry> l = D.upgradeLevels;
            bool found = false;
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].id == trayId)
                {
                    UpgradeEntry e = l[i]; e.level = Mathf.Clamp(e.level, 0, TrayStats.MaxUpgrade) + 1; l[i] = e; found = true; break;
                }
            }
            if (!found) { UpgradeEntry n = new UpgradeEntry(); n.id = trayId; n.level = 1; l.Add(n); }
            Services.Save.Save();
            Raise();
            return true;
        }

        private void Raise() { if (OnChanged != null) OnChanged(); }
    }
}
