using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>Thanh tiến trình bo góc (không dùng Slider để tránh méo góc khi fill).</summary>
    public class UIBar : MonoBehaviour
    {
        public RectTransform fill;
        public Image fillImage;
        [Range(0, 1)] public float value = 0.5f;

        public void Set(float v)
        {
            value = Mathf.Clamp01(v);
            if (fill) fill.anchorMax = new Vector2(Mathf.Max(0.001f, value), 1f);
        }

        private void OnValidate() => Set(value);
    }
}
