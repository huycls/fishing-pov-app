using FishingPOV.Data;
using UnityEngine;

namespace FishingPOV.Fishing
{
    /// <summary>
    /// Chất lượng cá: Thường / Bạc / Vàng / Bạch kim.
    /// - Chất lượng gốc theo độ to so với trung bình của loài (z-score).
    /// - Câu HOÀN HẢO nâng thêm 1 bậc nếu cá đã từ Bạc trở lên.
    /// Chỉ ảnh hưởng xu/XP trên máy, KHÔNG gửi lên bảng xếp hạng (server không kiểm chứng được "hoàn hảo").
    /// </summary>
    public static class FishQuality
    {
        public const int Normal = 0, Silver = 1, Gold = 2, Platinum = 3;

        public static readonly string[] Names = { "Thường", "Bạc", "Vàng", "Bạch kim" };
        public static readonly float[] CoinMultipliers = { 1f, 1.25f, 1.5f, 2f };
        public static readonly Color[] Colors =
        {
            new Color(0.85f, 0.87f, 0.89f), new Color(0.78f, 0.86f, 0.95f), new Color(1f, 0.8f, 0.25f), new Color(0.75f, 0.6f, 1f)
        };

        /// <summary>Ngưỡng z-score cho Bạc / Vàng.</summary>
        public static float SilverZ = 0.4f, GoldZ = 1.5f;

        public static int Compute(FishSpecies sp, int weightG, bool perfect)
        {
            float z = (weightG / 1000f - sp.meanWeightKg) / Mathf.Max(0.01f, sp.stdDevKg);
            int q = z >= GoldZ ? Gold : z >= SilverZ ? Silver : Normal;
            if (perfect && q >= Silver) q++;
            return Mathf.Clamp(q, Normal, Platinum);
        }

        public static string Name(int q) => Names[Mathf.Clamp(q, 0, Names.Length - 1)];
        public static Color ColorOf(int q) => Colors[Mathf.Clamp(q, 0, Colors.Length - 1)];
        public static float CoinMultiplier(int q) => CoinMultipliers[Mathf.Clamp(q, 0, CoinMultipliers.Length - 1)];
    }
}
