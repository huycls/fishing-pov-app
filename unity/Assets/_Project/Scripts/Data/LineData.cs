using UnityEngine;

namespace FishingPOV.Data
{
    [CreateAssetMenu(menuName = "FishingPOV/Gear/Line", fileName = "Line_")]
    public class LineData : GearItem
    {
        public override GearSlot Slot => GearSlot.Line;
        [Tooltip("Lực căng tối đa trước khi đứt (đơn vị nội bộ, 1 = cơ bản)")] public float breakStrength = 1f;
    }
}
