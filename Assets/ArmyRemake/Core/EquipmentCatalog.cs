using System;
using System.Collections.Generic;

namespace ArmyRemake.Core
{
    public sealed class EquipmentCatalog
    {
        private readonly List<EquipmentDefinition> _items = new();
        private readonly Dictionary<string, EquipmentDefinition> _byId = new(StringComparer.Ordinal);

        public IReadOnlyList<EquipmentDefinition> Items => _items;

        public void Add(EquipmentDefinition item)
        {
            item.Validate();
            if (_byId.ContainsKey(item.Id)) throw new InvalidOperationException("Duplicate equipment ID: " + item.Id);
            _items.Add(item);
            _byId.Add(item.Id, item);
        }

        public EquipmentDefinition Find(string id) => id != null && _byId.TryGetValue(id, out EquipmentDefinition item)
            ? item
            : null;

        public List<EquipmentDefinition> FindBySlot(EquipmentSlot slot)
        {
            var result = new List<EquipmentDefinition>();
            foreach (EquipmentDefinition item in _items)
                if (item.Slot == slot) result.Add(item);
            return result;
        }

        public static EquipmentCatalog CreatePrototype()
        {
            var catalog = new EquipmentCatalog();
            AddUniformSet(catalog, "swat", "SWAT", 1, 8000, new StatBlock(35, 6, 10, 2));
            AddUniformSet(catalog, "sas", "SAS", 2, 12000, new StatBlock(48, 8, 13, 3));
            AddUniformSet(catalog, "cyber", "CYBER", 3, 18000, new StatBlock(62, 13, 15, 5));
            AddUniformSet(catalog, "seal", "SEAL", 4, 26000, new StatBlock(78, 17, 19, 7));
            AddUniformSet(catalog, "delta", "DELTA", 5, 36000, new StatBlock(96, 22, 24, 9));

            catalog.Add(Item("hair_scout", "Tóc trinh sát", EquipmentSlot.Hair, "hair", 1, 3500, new StatBlock(0, 2, 0, 5), "Kiểu tóc gọn nhẹ của tân binh."));
            catalog.Add(Item("hair_ace", "Tóc át chủ bài", EquipmentSlot.Hair, "hair", 3, 11000, new StatBlock(0, 5, 1, 12), "Tăng may mắn và một ít tấn công."));

            catalog.Add(WeaponItem("weapon_rifle_1", "Súng trường I", 1, 9000, WeaponDefinition.TrainingRifle(), new StatBlock(0, 28, 0, 2)));
            catalog.Add(WeaponItem("weapon_at_1", "AT I", 2, 15000, new WeaponDefinition
            {
                Id = "at_01", DisplayName = "AT I", BaseDamage = 230, ExplosionRadius = 2.05f,
                MinLaunchSpeed = 8f, MaxLaunchSpeed = 22f, Gravity = 10.2f, WindFactor = 1.08f,
                TerrainDamage = 1.25f
            }, new StatBlock(0, 42, 0, 1)));
            catalog.Add(WeaponItem("weapon_laser_1", "Laser I", 4, 32000, WeaponDefinition.Laser(), new StatBlock(0, 55, 0, 4)));

            catalog.Add(Item("support_medkit", "Cứu thương", EquipmentSlot.Support, "support", 1, 4500, new StatBlock(80, 0, 0, 0), "Hồi phục trong trận; chức năng chiến đấu sẽ nối ở M1."));
            catalog.Add(Item("support_armor", "Giáp tăng cường", EquipmentSlot.Support, "support", 2, 7800, new StatBlock(0, 0, 16, 0), "Tăng phòng thủ khi mang theo."));
            return catalog;
        }

        private static void AddUniformSet(
            EquipmentCatalog catalog,
            string id,
            string name,
            int tier,
            int basePrice,
            StatBlock totalStats)
        {
            catalog.Add(Item($"head_{id}", $"Đầu {name}", EquipmentSlot.Head, id, tier, basePrice,
                Share(totalStats, 24, 20, 34, 22), $"Nón quân trang {name}."));
            catalog.Add(Item($"body_{id}", $"Áo {name}", EquipmentSlot.Body, id, tier, basePrice + 900,
                Share(totalStats, 42, 38, 44, 28), $"Áo quân trang {name}."));
            catalog.Add(Item($"legs_{id}", $"Quần {name}", EquipmentSlot.Legs, id, tier, basePrice + 500,
                Share(totalStats, 24, 27, 16, 22), $"Quần quân trang {name}."));
            catalog.Add(Item($"backpack_{id}", $"Ba lô {name}", EquipmentSlot.Backpack, id, tier, basePrice + 1300,
                Share(totalStats, 10, 15, 6, 28), $"Ba lô {name}, sẽ mở ô chứa đồ trong trận ở M2."));
        }

        private static StatBlock Share(StatBlock stats, int health, int attack, int defense, int luck) => new(
            Scale(stats.Health, health), Scale(stats.Attack, attack), Scale(stats.Defense, defense), Scale(stats.Luck, luck));

        private static int Scale(int value, int percent) => Math.Max(value > 0 ? 1 : 0, (int)Math.Round(value * percent / 100f));

        private static EquipmentDefinition Item(
            string id,
            string name,
            EquipmentSlot slot,
            string setId,
            int tier,
            int price,
            StatBlock stats,
            string description) => new()
        {
            Id = id,
            DisplayName = name,
            Slot = slot,
            SetId = setId,
            Tier = tier,
            RequiredLevel = tier,
            Price = price,
            Stats = stats,
            Description = description
        };

        private static EquipmentDefinition WeaponItem(
            string id,
            string name,
            int tier,
            int price,
            WeaponDefinition weapon,
            StatBlock stats)
        {
            EquipmentDefinition result = Item(id, name, EquipmentSlot.Weapon, "weapon", tier, price, stats, "Vũ khí cấp " + tier + ".");
            result.Weapon = weapon;
            return result;
        }
    }
}
