using UnityEngine;

namespace FishingPOV.UI
{
    /// <summary>Co RectTransform vào vùng an toàn của màn hình (tránh tai thỏ / đục lỗ / thanh điều hướng).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        private Rect _last;
        private Vector2Int _lastSize;

        private void Update()
        {
            var sa = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (sa == _last && size == _lastSize) return;
            _last = sa; _lastSize = size;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
