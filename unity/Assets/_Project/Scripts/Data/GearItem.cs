using UnityEngine;

namespace FishingPOV.Data
{
    public enum GearSlot { Rod, Line, Bait }

    /// <summary>Lớp cơ sở cho mọi vật phẩm có thể mua/mở khóa.</summary>
    public abstract class GearItem : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        [Range(1, 10)] public int tier = 1;
        public int price = 100;
        [Tooltip("Cấp người chơi tối thiểu để mua")]
        public int unlockLevel = 1;
        [Tooltip("Số cá tối thiểu đã câu để mở khóa (0 = không yêu cầu)")]
        public int unlockTotalCatches = 0;
        public abstract GearSlot Slot { get; }
    }
}
