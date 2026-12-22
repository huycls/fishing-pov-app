using System;
using System.Collections.Generic;
using FishingPOV.Data;
using FishingPOV.Save;
using UnityEngine;

namespace FishingPOV.Progression
{
    public struct CatchReward
    {
        public int xp;
        public int coins;
        public bool isNewSpecies;
        public bool isPersonalBest;
        public int levelsGained;
        public int quality;
        public bool perfect;
    }

    /// <summary>
    /// XP, cấp độ, xu, mở khóa bãi câu và vật phẩm.
    /// Toàn bộ công thức cân bằng nằm ở đây để dễ chỉnh (sau này có thể chuyển sang Remote Config).
    /// </summary>
    public class ProgressionService
    {
        public event Action<int> OnLevelUp;                 // level mới
        public event Action<FishingSpot> OnSpotUnlocked;
        public event Action<GearItem> OnGearAvailable;      // vật phẩm mới có thể mua
        public event Action OnChanged;

        private readonly GameDatabase _db;
        private readonly PlayerProfile _p;

        // ===== Thông số cân bằng =====
        public static int XpForLevel(int level) => Mathf.RoundToInt(100f * Mathf.Pow(level, 1.5f));
        private const float RarityXpMul = 0.75f;   // mỗi bậc hiếm +75% XP
        private const float SizeBonusMax = 1.0f;   // cá to nhất được tối đa +100% thưởng
        private const float PerfectXpMul = 2f;     // câu hoàn hảo x2 XP

        public ProgressionService(GameDatabase db, PlayerProfile profile)
        {
            _db = db;
            _p = profile;
        }

        public static void InitNewProfile(PlayerProfile p, GameDatabase db)
        {
            p.installId = Guid.NewGuid().ToString("N");
            void Give(GearItem g) { if (g != null && !p.ownedItemIds.Contains(g.id)) p.ownedItemIds.Add(g.id); }
            Give(db.starterRod); Give(db.starterLine); Give(db.starterBait);
            p.equippedRodId = db.starterRod ? db.starterRod.id : null;
            p.equippedLineId = db.starterLine ? db.starterLine.id : null;
            p.equippedBaitId = db.starterBait ? db.starterBait.id : null;
            if (db.starterSpot)
            {
                p.unlockedSpotIds.Add(db.starterSpot.id);
                p.currentSpotId = db.starterSpot.id;
            }
        }

        public CatchReward ApplyCatch(CatchRecord r, FishSpecies sp)
        {
            var reward = new CatchReward { quality = r.quality, perfect = r.perfect };
            var stats = _p.GetStats(sp.id, false);
            reward.isNewSpecies = stats == null;
            stats = stats ?? _p.GetStats(sp.id, true);

            if (stats.count == 0) stats.firstCaughtMs = r.timestampMs;
            stats.count++;
            if (r.quality > stats.bestQuality) stats.bestQuality = r.quality;
            if (r.perfect) stats.perfectCount++;
            if (r.weightG > stats.bestWeightG)
            {
                reward.isPersonalBest = stats.count > 1;
                stats.bestWeightG = r.weightG;
                stats.bestLengthMm = r.lengthMm;
            }

            float sizeT = Mathf.InverseLerp(sp.minWeightKg, sp.maxWeightKg, r.WeightKg);
            float mul = (1f + (int)sp.rarity * RarityXpMul) * (1f + sizeT * SizeBonusMax);
            reward.xp = Mathf.RoundToInt(sp.xpReward * mul * (reward.isNewSpecies ? 2f : 1f) * (r.perfect ? PerfectXpMul : 1f));
            reward.coins = Mathf.RoundToInt(sp.coinReward * mul * Fishing.FishQuality.CoinMultiplier(r.quality));

            _p.totalCatches++;
            _p.coins += reward.coins;
            reward.levelsGained = AddXp(reward.xp);

            CheckUnlocks();
            OnChanged?.Invoke();
            return reward;
        }

        private int AddXp(int amount)
        {
            int gained = 0;
            _p.xp += amount;
            while (_p.xp >= XpForLevel(_p.level))
            {
                _p.xp -= XpForLevel(_p.level);
                _p.level++;
                gained++;
                OnLevelUp?.Invoke(_p.level);
            }
            return gained;
        }

        // ===== Mở khóa =====
        public bool MeetsRequirement(int level, int catches) => _p.level >= level && _p.totalCatches >= catches;

        public bool IsGearAvailable(GearItem g) => MeetsRequirement(g.unlockLevel, g.unlockTotalCatches);
        public bool IsSpotAvailable(FishingSpot s) => MeetsRequirement(s.unlockLevel, s.unlockTotalCatches);

        private readonly HashSet<string> _announced = new HashSet<string>();

        public void CheckUnlocks()
        {
            foreach (var s in _db.spots)
            {
                if (s == null || _p.HasSpot(s.id) || !IsSpotAvailable(s)) continue;
                if (s.unlockPrice <= 0)
                {
                    _p.unlockedSpotIds.Add(s.id);
                    OnSpotUnlocked?.Invoke(s);
                }
            }
            foreach (var g in _db.AllGear())
            {
                if (_p.Owns(g.id) || !IsGearAvailable(g) || _announced.Contains(g.id)) continue;
                _announced.Add(g.id);
                OnGearAvailable?.Invoke(g);
            }
        }

        // ===== Cửa hàng =====
        public bool TryBuyGear(GearItem g, out string error)
        {
            error = null;
            if (_p.Owns(g.id)) { error = "Đã sở hữu"; return false; }
            if (!IsGearAvailable(g)) { error = $"Cần cấp {g.unlockLevel} và {g.unlockTotalCatches} cá"; return false; }
            if (_p.coins < g.price) { error = "Không đủ xu"; return false; }
            _p.coins -= g.price;
            _p.ownedItemIds.Add(g.id);
            OnChanged?.Invoke();
            return true;
        }

        public bool TryBuySpot(FishingSpot s, out string error)
        {
            error = null;
            if (_p.HasSpot(s.id)) { error = "Đã mở"; return false; }
            if (!IsSpotAvailable(s)) { error = $"Cần cấp {s.unlockLevel} và {s.unlockTotalCatches} cá"; return false; }
            if (_p.coins < s.unlockPrice) { error = "Không đủ xu"; return false; }
            _p.coins -= s.unlockPrice;
            _p.unlockedSpotIds.Add(s.id);
            OnSpotUnlocked?.Invoke(s);
            OnChanged?.Invoke();
            return true;
        }

        public bool Equip(GearItem g)
        {
            if (!_p.Owns(g.id)) return false;
            switch (g.Slot)
            {
                case GearSlot.Rod: _p.equippedRodId = g.id; break;
                case GearSlot.Line: _p.equippedLineId = g.id; break;
                case GearSlot.Bait: _p.equippedBaitId = g.id; break;
            }
            OnChanged?.Invoke();
            return true;
        }
    }
}
