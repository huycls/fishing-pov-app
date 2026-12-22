using UnityEngine;

namespace FishingPOV.Data
{
    [CreateAssetMenu(menuName = "FishingPOV/Gear/Bait", fileName = "Bait_")]
    public class BaitData : GearItem
    {
        public override GearSlot Slot => GearSlot.Bait;
        [Tooltip("<1 = cá cắn nhanh hơn")] public float biteTimeMul = 1f;
        [Tooltip("Tăng trọng số cá hiếm")] [Range(0f, 2f)] public float rarityBonus = 0f;
    }
}
