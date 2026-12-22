using UnityEngine;

namespace FishingPOV.Fishing
{
    /// <summary>Vẽ dây câu từ đầu cần tới phao, dây võng xuống khi chùng, thẳng khi căng.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class FishingLineVisual : MonoBehaviour
    {
        public Transform rodTip;
        public Transform bobber;
        [Range(4, 40)] public int segments = 20;
        public float maxSag = 1.5f;

        [HideInInspector] public float tension = 0.2f;

        private LineRenderer _lr;

        private void Awake()
        {
            _lr = GetComponent<LineRenderer>();
            _lr.positionCount = segments + 1;
            _lr.useWorldSpace = true;
        }

        private void LateUpdate()
        {
            if (rodTip == null || bobber == null) return;
            if (_lr.positionCount != segments + 1) _lr.positionCount = segments + 1;

            var a = rodTip.position;
            var b = bobber.position;
            float dist = Vector3.Distance(a, b);
            float sag = maxSag * Mathf.Clamp01(1f - tension) * Mathf.Clamp01(dist / 10f);
            var mid = (a + b) * 0.5f + Vector3.down * sag;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                // Bezier bậc 2
                var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b;
                _lr.SetPosition(i, p);
            }
        }
    }
}
