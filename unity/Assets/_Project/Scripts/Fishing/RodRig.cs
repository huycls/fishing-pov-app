using UnityEngine;

namespace FishingPOV.Fishing
{
    /// <summary>
    /// Điều khiển tay + cần trong góc nhìn POV:
    /// - Lắc nhẹ khi đứng yên (thở), vung cần khi quăng, cong cần theo lực căng, rung khi cá vùng.
    /// Gắn lên object "HandsRoot" là con của Camera.
    /// Hiện tại cần là khối cứng xoay quanh tay; khi có model thật thì thay bằng bone/blend shape.
    /// </summary>
    public class RodRig : MonoBehaviour
    {
        public Transform rodPivot;     // khớp xoay của cần (ở tay phải)
        public Transform rodTip;       // đầu cần, dây câu nối từ đây
        public float idleSway = 0.6f;
        public float maxBendAngle = 25f;
        public float castBackAngle = 50f;

        [HideInInspector] public float tension;
        [HideInInspector] public bool fishRunning;

        private Quaternion _pivotRest;
        private Vector3 _rootRest;
        private float _castAnim = -1f; // -1 = không quăng

        private void Awake()
        {
            if (rodPivot) _pivotRest = rodPivot.localRotation;
            _rootRest = transform.localPosition;
        }

        public void PlayCast(float duration = 0.45f) { _castAnim = 0f; _castDuration = duration; }
        private float _castDuration = 0.45f;

        private void LateUpdate()
        {
            float t = Time.time;
            // thở / lắc tay
            var sway = new Vector3(Mathf.Sin(t * 0.9f) * 0.004f, Mathf.Sin(t * 1.3f) * 0.003f, 0f) * idleSway;
            // rung khi căng
            float shake = Mathf.Clamp01(tension) * (fishRunning ? 0.012f : 0.004f);
            sway += new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
            transform.localPosition = _rootRest + sway;

            if (rodPivot == null) return;

            // Quy ước: góc dương = cần chúi về phía trước/xuống mặt nước, góc âm = dựng lên/ngả ra sau
            float angle = Mathf.Clamp01(tension) * maxBendAngle; // cá kéo -> cần chúi xuống
            if (_castAnim >= 0f)
            {
                _castAnim += Time.deltaTime / _castDuration;
                // 0-0.4: ngả ra sau, 0.4-1: vung về trước
                angle = _castAnim < 0.4f
                    ? Mathf.Lerp(0f, -castBackAngle, _castAnim / 0.4f)
                    : Mathf.Lerp(-castBackAngle, 15f, (_castAnim - 0.4f) / 0.6f);
                if (_castAnim >= 1f) _castAnim = -1f;
            }
            rodPivot.localRotation = _pivotRest * Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
