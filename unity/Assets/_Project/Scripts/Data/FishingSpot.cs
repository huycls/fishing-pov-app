using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingPOV.Data
{
    [Serializable]
    public class SpotFishEntry
    {
        public FishSpecies species;
        [Tooltip("Trọng số xuất hiện tương đối tại bãi này")]
        public float weight = 10f;
    }

    /// <summary>Một bối cảnh/bãi câu (hồ, sông, biển...). Mỗi bãi có thể là 1 scene riêng.</summary>
    [CreateAssetMenu(menuName = "FishingPOV/Fishing Spot", fileName = "Spot_")]
    public class FishingSpot : ScriptableObject
    {
        public string id = "lake";
        public string displayName = "Hồ yên bình";
        [TextArea] public string description;
        public Sprite thumbnail;
        public string sceneName = "Fishing_Lake";

        [Header("Điều kiện mở khóa")]
        public int unlockLevel = 1;
        public int unlockTotalCatches = 0;
        public int unlockPrice = 0;

        [Header("Cá ở bãi này")]
        public List<SpotFishEntry> fish = new List<SpotFishEntry>();

        [Header("Nhịp chơi")]
        [Tooltip("Thời gian chờ cá cắn cơ bản (giây)")] public Vector2 biteWaitRange = new Vector2(3f, 12f);
        public float maxCastDistance = 25f;
    }
}
