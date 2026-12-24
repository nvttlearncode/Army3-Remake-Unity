using System;
using System.Collections.Generic;

namespace ArmyRemake.Core
{
    public sealed class PlayerProfile
    {
        private readonly Dictionary<string, int> _inventory = new(StringComparer.Ordinal);
        private readonly Dictionary<EquipmentSlot, string> _equipped = new();
        private readonly Dictionary<string, int> _upgradeLevels = new(StringComparer.Ordinal);

        public string Name { get; set; } = "Sẵn sàng";
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int Gold { get; private set; } = 999999;
        public int Gems { get; private set; } = 9999;
        public int PotentialPoints { get; private set; } = 5;
        public int GemFragments { get; private set; } = 30;
        public int FusedGemLevel { get; private set; }
        public StatBlock BaseStats { get; private set; } = new(1000, 100, 80, 10);
        public IReadOnlyDictionary<string, int> Inventory => _inventory;
        public IReadOnlyDictionary<EquipmentSlot, string> Equipped => _equipped;

        public bool Owns(string itemId) => itemId != null && _inventory.TryGetValue(itemId, out int count) && count > 0;

        public bool TryBuy(EquipmentDefinition item, out string message)
        {
            if (item == null) { message = "Vật phẩm không tồn tại."; return false; }
            if (Level < item.RequiredLevel) { message = $"Cần cấp {item.RequiredLevel}."; return false; }
            if (item.Currency == CurrencyKind.Gold)
            {
                if (Gold < item.Price) { message = "Không đủ xu."; return false; }
                Gold -= item.Price;
            }
            else
            {
                if (Gems < item.Price) { message = "Không đủ ngọc."; return false; }
                Gems -= item.Price;
            }
            _inventory[item.Id] = Owns(item.Id) ? _inventory[item.Id] + 1 : 1;
            message = "Đã mua " + item.DisplayName + ".";
            return true;
        }

        public bool TryEquip(EquipmentDefinition item, out string message)
        {
            if (item == null || !Owns(item.Id)) { message = "Bạn chưa sở hữu vật phẩm này."; return false; }
            _equipped[item.Slot] = item.Id;
            message = "Đã trang bị " + item.DisplayName + ".";
            return true;
        }

        public EquipmentDefinition EquippedItem(EquipmentSlot slot, EquipmentCatalog catalog) =>
            _equipped.TryGetValue(slot, out string id) ? catalog.Find(id) : null;

        public int UpgradeLevel(string itemId) => itemId != null && _upgradeLevels.TryGetValue(itemId, out int level) ? level : 0;

        public StatBlock TotalStats(EquipmentCatalog catalog)
        {
            StatBlock result = BaseStats;
            foreach (string id in _equipped.Values)
            {
                EquipmentDefinition item = catalog.Find(id);
                if (item != null) result += UpgradedStats(item.Stats, UpgradeLevel(id));
            }
            result.Luck += FusedGemLevel * 3;
            return result;
        }

        public bool TryUpgrade(EquipmentDefinition item, out string message)
        {
            if (item == null || !Owns(item.Id)) { message = "Bạn chưa sở hữu vật phẩm này."; return false; }
            int current = UpgradeLevel(item.Id);
            if (current >= 10) { message = "Trang bị đã đạt cấp nâng tối đa."; return false; }
            int cost = Math.Max(1000, item.Price * (current + 1) / 3);
            if (Gold < cost) { message = $"Cần {cost:N0} xu."; return false; }
            Gold -= cost;
            _upgradeLevels[item.Id] = current + 1;
            message = $"{item.DisplayName} đã nâng lên +{current + 1}.";
            return true;
        }

        public bool TryFuseGem(out string message)
        {
            int fragmentCost = 3 + FusedGemLevel * 2;
            int goldCost = 2000 + FusedGemLevel * 1500;
            if (GemFragments < fragmentCost) { message = $"Cần {fragmentCost} mảnh ngọc."; return false; }
            if (Gold < goldCost) { message = $"Cần {goldCost:N0} xu."; return false; }
            GemFragments -= fragmentCost;
            Gold -= goldCost;
            FusedGemLevel++;
            message = $"Đã ghép ngọc cấp {FusedGemLevel}; May mắn +{FusedGemLevel * 3}.";
            return true;
        }

        public bool SpendPotential(string stat, out string message)
        {
            if (PotentialPoints <= 0) { message = "Đã hết điểm tiềm năng."; return false; }
            StatBlock next = BaseStats;
            switch (stat)
            {
                case "health": next.Health += 20; break;
                case "attack": next.Attack += 2; break;
                case "defense": next.Defense += 2; break;
                case "luck": next.Luck += 2; break;
                default: message = "Chỉ số không hợp lệ."; return false;
            }
            BaseStats = next;
            PotentialPoints--;
            message = "Đã cộng điểm tiềm năng.";
            return true;
        }

        public static PlayerProfile CreatePrototype(EquipmentCatalog catalog)
        {
            var profile = new PlayerProfile();
            string[] starterItems = { "head_swat", "body_swat", "legs_swat", "backpack_swat", "weapon_rifle_1", "support_medkit" };
            foreach (string id in starterItems)
            {
                EquipmentDefinition item = catalog.Find(id);
                if (item == null) continue;
                profile._inventory[id] = 1;
                profile._equipped[item.Slot] = id;
            }
            return profile;
        }

        private static StatBlock UpgradedStats(StatBlock stats, int level) => new(
            UpgradeValue(stats.Health, level),
            UpgradeValue(stats.Attack, level),
            UpgradeValue(stats.Defense, level),
            UpgradeValue(stats.Luck, level));

        private static int UpgradeValue(int value, int level)
        {
            if (value <= 0 || level <= 0) return value;
            int gainPerLevel = Math.Max(1, (int)Math.Round(value * 0.08f));
            return value + gainPerLevel * level;
        }
    }
}
