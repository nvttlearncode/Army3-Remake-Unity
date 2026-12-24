using System;

namespace ArmyRemake.Core
{
    public enum EquipmentSlot
    {
        Head,
        Body,
        Legs,
        Backpack,
        Hair,
        Weapon,
        Support
    }

    public enum CurrencyKind
    {
        Gold,
        Gem
    }

    [Serializable]
    public struct StatBlock
    {
        public int Health;
        public int Attack;
        public int Defense;
        public int Luck;

        public StatBlock(int health, int attack, int defense, int luck)
        {
            Health = health;
            Attack = attack;
            Defense = defense;
            Luck = luck;
        }

        public static StatBlock operator +(StatBlock left, StatBlock right) => new(
            left.Health + right.Health,
            left.Attack + right.Attack,
            left.Defense + right.Defense,
            left.Luck + right.Luck);
    }

    [Serializable]
    public sealed class EquipmentDefinition
    {
        public string Id = string.Empty;
        public string DisplayName = string.Empty;
        public EquipmentSlot Slot;
        public string SetId = string.Empty;
        public int Tier = 1;
        public int RequiredLevel = 1;
        public int Price;
        public CurrencyKind Currency = CurrencyKind.Gold;
        public StatBlock Stats;
        public string Description = string.Empty;
        public WeaponDefinition Weapon;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id)) throw new InvalidOperationException("Equipment ID is required.");
            if (string.IsNullOrWhiteSpace(DisplayName)) throw new InvalidOperationException($"{Id}: display name is required.");
            if (Tier < 1 || RequiredLevel < 1) throw new InvalidOperationException($"{Id}: invalid tier or required level.");
            if (Price < 0) throw new InvalidOperationException($"{Id}: price cannot be negative.");
            Weapon?.Validate();
        }
    }
}
