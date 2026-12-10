using UnityEngine;

namespace TowerDefense.Ranked
{
    internal static class RankedTiers
    {
        internal static readonly string[] Names = { "Đồng", "Bạc", "Vàng", "Bạch Kim", "Kim Cương", "Huyền Thoại" };
        internal static readonly Color[] Colors =
        {
            new Color32(215, 142, 94, 255), new Color32(210, 221, 230, 255),
            new Color32(255, 203, 83, 255), new Color32(116, 226, 191, 255),
            new Color32(146, 198, 255, 255), new Color32(246, 164, 255, 255)
        };
        private static readonly int[] Thresholds = { 1100, 1250, 1400, 1550, 1750 };

        internal static int LowerThreshold(int tier) => tier > 0 ? Thresholds[tier - 1] : 0;
        internal static int NextThreshold(int tier) => tier < Thresholds.Length ? Thresholds[tier] : 0;

        internal static string EloRange(int tier)
        {
            if (tier == 0) return $"Dưới {Thresholds[0]} Elo";
            int minimum = Thresholds[tier - 1];
            return tier == Thresholds.Length ? $"Từ {minimum} Elo" : $"{minimum}–{Thresholds[tier] - 1} Elo";
        }

        internal static int Tier(int rating)
        {
            int index = 0;
            while (index < Thresholds.Length && rating >= Thresholds[index]) index++;
            return index;
        }
    }
}
