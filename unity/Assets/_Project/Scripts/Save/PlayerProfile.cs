using System;
using System.Collections.Generic;

namespace FishingPOV.Save
{
    [Serializable]
    public class SpeciesStats
    {
        public string speciesId;
        public int count;
        public int bestWeightG;
        public int bestLengthMm;
        public long firstCaughtMs;
        public int bestQuality;
        public int perfectCount;
    }

    /// <summary>
    /// Toàn bộ dữ liệu người chơi lưu trên máy. Dùng JsonUtility nên chỉ dùng List, không dùng Dictionary.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public int saveVersion = 1;

        // Danh tính
        public string installId;        // GUID tạo lần đầu mở app
        public string playerId;         // uid Firebase (rỗng nếu chưa từng online)
        public string refreshToken;     // token để lấy lại idToken
        public string displayName = "Cần thủ";

        // Tiến trình
        public int level = 1;
        public int xp;
        public int coins = 100;
        public int totalCatches;

        // Kho đồ
        public List<string> ownedItemIds = new List<string>();
        public List<string> unlockedSpotIds = new List<string>();
        public string equippedRodId;
        public string equippedLineId;
        public string equippedBaitId;
        public string currentSpotId;

        // Bộ sưu tập (Fishdex)
        public List<SpeciesStats> species = new List<SpeciesStats>();

        // Sổ câu cá + đồng bộ
        public List<CatchRecord> catches = new List<CatchRecord>();
        public long lastSeq;
        public string lastHash;
        public long lastSyncMs;
        public long serverTimeOffsetMs; // serverTime - clientTime ở lần sync gần nhất

        // Cài đặt
        public bool hapticsOn = true;
        public float sfxVolume = 1f;

        public SpeciesStats GetStats(string speciesId, bool create)
        {
            foreach (var s in species) if (s.speciesId == speciesId) return s;
            if (!create) return null;
            var n = new SpeciesStats { speciesId = speciesId };
            species.Add(n);
            return n;
        }

        public bool Owns(string itemId) => ownedItemIds.Contains(itemId);
        public bool HasSpot(string spotId) => unlockedSpotIds.Contains(spotId);
    }
}
