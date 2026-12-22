using System;
using UnityEngine;

namespace FishingPOV.Data
{
    public enum Rarity { Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4 }

    /// <summary>Kiểu vùng vẫy khi kéo - người chơi "đọc" được cá qua độ rung của cần.</summary>
    public enum FishBehavior
    {
        Mixed = 0,   // Thất thường: kiểu cơ bản
        Smooth = 1,  // Êm: kéo đều, ít vùng
        Sinker = 2,  // Lao sâu: lực nặng, vùng dài, kéo dây ra rất nhanh
        Floater = 3, // Nổi lặn: có những nhịp thả lỏng đột ngột -> dễ chùng dây
        Dart = 4     // Giật cục: giật mạnh, ngắn, liên tục
    }

    public static class FishBehaviorInfo
    {
        public static string Name(FishBehavior b)
        {
            switch (b)
            {
                case FishBehavior.Smooth: return "Êm";
                case FishBehavior.Sinker: return "Lao sâu";
                case FishBehavior.Floater: return "Nổi lặn";
                case FishBehavior.Dart: return "Giật cục";
                default: return "Thất thường";
            }
        }
    }

    [Flags]
    public enum TimeOfDayMask
    {
        None = 0,
        Dawn = 1 << 0,   // 05h-08h
        Day = 1 << 1,    // 08h-17h
        Dusk = 1 << 2,   // 17h-20h
        Night = 1 << 3,  // 20h-05h
        All = Dawn | Day | Dusk | Night
    }

    /// <summary>
    /// Định nghĩa 1 loài cá. Tạo bằng: Create > FishingPOV > Fish Species.
    /// LƯU Ý: các thông số min/max weight được server dùng để chống gian lận,
    /// sau khi sửa nhớ chạy menu "FishingPOV/Export Game Data JSON".
    /// </summary>
    [CreateAssetMenu(menuName = "FishingPOV/Fish Species", fileName = "Fish_")]
    public class FishSpecies : ScriptableObject
    {
        [Header("Định danh")]
        public string id = "carp";
        public string displayName = "Cá chép";
        public Rarity rarity = Rarity.Common;
        public Sprite icon;
        public GameObject prefab;

        [Header("Kích thước (kg) - phân phối chuẩn, bị kẹp trong [min,max]")]
        public float minWeightKg = 0.5f;
        public float maxWeightKg = 12f;
        public float meanWeightKg = 2.5f;
        public float stdDevKg = 1.2f;
        [Tooltip("Hệ số quy đổi cân nặng -> chiều dài: length(cm) = k * cbrt(weight(g))")]
        public float lengthFactor = 4.6f;

        [Header("Điều kiện xuất hiện")]
        public TimeOfDayMask activeTime = TimeOfDayMask.All;
        [Tooltip("Mồi ưa thích (id). Để trống = ăn mọi loại mồi.")]
        public string[] preferredBaitIds = Array.Empty<string>();

        [Header("Độ khó khi kéo")]
        public FishBehavior behavior = FishBehavior.Mixed;
        [Range(0.1f, 5f)] public float strength = 1f;      // lực vùng vẫy
        [Range(0.1f, 5f)] public float stamina = 1f;       // lâu mệt
        [Range(0f, 1f)] public float erratic = 0.3f;       // độ giật bất thường

        [Header("Phần thưởng")]
        public int xpReward = 10;
        public int coinReward = 5;

        public float RollLengthCm(float weightKg)
        {
            return lengthFactor * Mathf.Pow(weightKg * 1000f, 1f / 3f);
        }
    }
}
