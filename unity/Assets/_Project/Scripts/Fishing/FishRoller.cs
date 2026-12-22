using System;
using System.Collections.Generic;
using FishingPOV.Data;
using UnityEngine;

namespace FishingPOV.Fishing
{
    public struct RolledFish
    {
        public FishSpecies species;
        public int weightG;
        public int lengthMm;
    }

    public static class TimeOfDayUtil
    {
        public static TimeOfDayMask FromHour(int hour)
        {
            if (hour >= 5 && hour < 8) return TimeOfDayMask.Dawn;
            if (hour >= 8 && hour < 17) return TimeOfDayMask.Day;
            if (hour >= 17 && hour < 20) return TimeOfDayMask.Dusk;
            return TimeOfDayMask.Night;
        }

        /// <summary>DayNightCycle gán vào đây để logic câu cá dùng đúng giờ của cảnh (kể cả khi tua giờ để test).</summary>
        public static Func<float> HourOverride;

        public static float CurrentHour()
        {
            if (HourOverride != null) return HourOverride();
            var n = DateTime.Now;
            return n.Hour + n.Minute / 60f;
        }

        /// <summary>Mặc định dùng giờ thật của máy -> câu đêm sẽ ra cá đêm.</summary>
        public static TimeOfDayMask Now() => FromHour(Mathf.FloorToInt(CurrentHour()) % 24);
    }

    /// <summary>
    /// Quyết định con cá nào cắn câu và nặng bao nhiêu.
    /// Server có logic kiểm tra tương ứng (backend/functions/src/validate.ts) -> sửa ở đây nhớ sửa bên đó.
    /// </summary>
    public static class FishRoller
    {
        private const float PreferredBaitMul = 2.5f;
        private const float NonPreferredBaitMul = 0.35f;
        private const float RarityBonusPerTier = 0.5f;

        /// <summary>Quăng càng xa (castDistance01 -> 1) cá càng có xu hướng to hơn.</summary>
        public static float DistanceSizeBonus = 0.35f;

        public static RolledFish? Roll(FishingSpot spot, RodData rod, BaitData bait, TimeOfDayMask time, System.Random rng, float castDistance01 = 0f)
        {
            var candidates = new List<(FishSpecies sp, float w)>();
            float total = 0f;

            foreach (var e in spot.fish)
            {
                if (e?.species == null || e.weight <= 0f) continue;
                var sp = e.species;
                if ((sp.activeTime & time) == 0) continue;

                float w = e.weight;
                if (sp.preferredBaitIds != null && sp.preferredBaitIds.Length > 0)
                    w *= bait != null && Array.IndexOf(sp.preferredBaitIds, bait.id) >= 0 ? PreferredBaitMul : NonPreferredBaitMul;
                if (bait != null) w *= 1f + bait.rarityBonus * (int)sp.rarity * RarityBonusPerTier;

                candidates.Add((sp, w));
                total += w;
            }
            if (candidates.Count == 0) return null;

            double pick = rng.NextDouble() * total;
            FishSpecies chosen = candidates[candidates.Count - 1].sp;
            foreach (var c in candidates)
            {
                pick -= c.w;
                if (pick <= 0) { chosen = c.sp; break; }
            }

            float luck = rod != null ? rod.sizeLuck : 0f;
            float mean = chosen.meanWeightKg + (luck * 0.5f + Mathf.Clamp01(castDistance01) * DistanceSizeBonus) * chosen.stdDevKg;
            float kg = Mathf.Clamp(mean + (float)Gaussian(rng) * chosen.stdDevKg, chosen.minWeightKg, chosen.maxWeightKg);
            int weightG = Mathf.Max(1, Mathf.RoundToInt(kg * 1000f));
            // chiều dài dao động ±6% quanh công thức để cá cùng cân nặng không giống hệt nhau
            float lengthCm = chosen.RollLengthCm(weightG / 1000f) * (1f + (float)(rng.NextDouble() - 0.5) * 0.12f);

            return new RolledFish
            {
                species = chosen,
                weightG = weightG,
                lengthMm = Mathf.RoundToInt(lengthCm * 10f)
            };
        }

        /// <summary>Box–Muller, trả về số ngẫu nhiên phân phối chuẩn N(0,1).</summary>
        public static double Gaussian(System.Random rng)
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
