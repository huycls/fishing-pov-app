using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace FishingPOV.Fishing
{
    /// <summary>
    /// Đọc cảm ứng / chuột qua Input System (Pointer dùng chung cho cả 2).
    /// - Vuốt lên nhanh  -> SwipeUpPower (0..1) : quăng cần
    /// - Chạm nhanh      -> Tapped               : giật câu
    /// - Giữ             -> IsHolding            : quay máy thu dây
    /// Bấm trúng UI thì bỏ qua.
    /// </summary>
    public class FishingInput : MonoBehaviour
    {
        [Tooltip("Quãng vuốt tối thiểu (tỉ lệ chiều cao màn hình)")]
        public float minSwipeFraction = 0.12f;
        [Tooltip("Quãng vuốt cho lực tối đa (tỉ lệ chiều cao màn hình)")]
        public float fullSwipeFraction = 0.45f;
        public float maxSwipeDuration = 0.7f;
        public float maxTapDuration = 0.25f;
        public float maxTapMovePx = 25f;

        public bool IsHolding { get; private set; }
        public bool Tapped { get; private set; }
        public bool Pressed { get; private set; }       // frame vừa nhấn xuống
        public float? SwipeUpPower { get; private set; }

        /// <summary>Độ lệch ngang khi vuốt (-1 trái .. 1 phải) để chỉnh hướng quăng.</summary>
        public float SwipeHorizontal { get; private set; }

        private Vector2 _startPos;
        private float _startTime;
        private bool _tracking;

        private void Update()
        {
            Tapped = false;
            Pressed = false;
            SwipeUpPower = null;

            var pointer = Pointer.current;
            if (pointer == null) { IsHolding = false; return; }

            var pos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                if (IsOverUI()) return;
                _tracking = true;
                _startPos = pos;
                _startTime = Time.unscaledTime;
                Pressed = true;
            }

            IsHolding = _tracking && pointer.press.isPressed;

            if (_tracking && pointer.press.wasReleasedThisFrame)
            {
                _tracking = false;
                IsHolding = false;
                var delta = pos - _startPos;
                float dur = Time.unscaledTime - _startTime;
                float h = Mathf.Max(1, Screen.height);

                if (dur <= maxTapDuration && delta.magnitude <= maxTapMovePx)
                {
                    Tapped = true;
                }
                else if (dur <= maxSwipeDuration && delta.y >= minSwipeFraction * h)
                {
                    float dist01 = Mathf.InverseLerp(minSwipeFraction * h, fullSwipeFraction * h, delta.y);
                    float speed01 = Mathf.InverseLerp(maxSwipeDuration, 0.08f, dur);
                    SwipeUpPower = Mathf.Clamp01(0.25f + 0.55f * dist01 + 0.2f * speed01);
                    // màn ngang: lấy cạnh ngắn làm chuẩn để vuốt chéo vẫn dễ ngắm
                    SwipeHorizontal = Mathf.Clamp(delta.x / (0.5f * Mathf.Min(Screen.width, Screen.height)), -1f, 1f);
                }
            }
        }

        private static bool IsOverUI()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }
    }
}
