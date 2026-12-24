using System;
using System.Collections.Generic;

namespace ArmyRemake.Core
{
    [Serializable]
    public sealed class SavedItem
    {
        public string Id = string.Empty;
        public int Count;
        public int UpgradeLevel;
    }

    [Serializable]
    public sealed class GameSettings
    {
        public int TargetFrameRate = 60;
        public float DragSensitivity = 1f;

        public void Normalize()
        {
            TargetFrameRate = TargetFrameRate == 30 ? 30 : 60;
            DragSensitivity = float.IsNaN(DragSensitivity) ? 1f : Math.Clamp(DragSensitivity, 0.5f, 2f);
        }
    }

    /// <summary>Chỉ dùng trường public và List để JsonUtility của Unity đọc, ghi được.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version;
        public string Name = string.Empty;
        public int Level;
        public int Experience;
        public int Gold;
        public int Gems;
        public int PotentialPoints;
        public int GemFragments;
        public int FusedGemLevel;
        public StatBlock BaseStats;
        public List<SavedItem> Items = new();
        public List<string> Equipped = new();
        public GameSettings Settings = new();
    }
}
