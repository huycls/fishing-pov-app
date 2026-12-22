using UnityEngine;

namespace FishingPOV.Data
{
    [CreateAssetMenu(menuName = "FishingPOV/Gear/Rod", fileName = "Rod_")]
    public class RodData : GearItem
    {
        public override GearSlot Slot => GearSlot.Rod;
        [Tooltip("Hệ số tầm quăng")] public float castDistanceMul = 1f;
        [Tooltip("Lực kéo của cần (giúp thu dây nhanh hơn)")] public float reelPower = 1f;
        [Tooltip("Độ đàn hồi: hấp thụ bớt lực giật của cá")] [Range(0f, 0.8f)] public float flexAbsorb = 0.2f;
        [Tooltip("Tăng nhẹ xác suất cá to (dịch phân phối size)")] [Range(0f, 1f)] public float sizeLuck = 0f;
        public GameObject prefab;
    }
}
