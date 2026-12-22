using UnityEngine;

namespace FishingPOV.Core
{
    /// <summary>
    /// Giữ góc nhìn NGANG cố định khi đổi tỉ lệ màn hình (16:9, 19.5:9, 20:9, tablet 4:3...).
    /// Unity mặc định cố định góc dọc, nên màn càng dài thì hình càng bị kéo giãn ở hai mép.
    /// Ở đây: góc dọc = suy ra từ góc ngang mong muốn, rồi kẹp trong [minVertical, maxVertical].
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public class CameraFovFit : MonoBehaviour
    {
        [Range(50f, 110f)] public float horizontalFov = 84f;
        [Range(30f, 70f)] public float minVertical = 44f;
        [Range(40f, 80f)] public float maxVertical = 62f;

        private Camera _cam;
        private float _lastAspect = -1f;

        private void OnEnable() { _cam = GetComponent<Camera>(); _lastAspect = -1f; }

        private void LateUpdate()
        {
            if (_cam == null) return;
            float aspect = _cam.aspect;
            if (Mathf.Abs(aspect - _lastAspect) < 1e-3f) return;
            _lastAspect = aspect;
            float v = 2f * Mathf.Atan(Mathf.Tan(horizontalFov * 0.5f * Mathf.Deg2Rad) / Mathf.Max(0.1f, aspect)) * Mathf.Rad2Deg;
            _cam.fieldOfView = Mathf.Clamp(v, minVertical, maxVertical);
        }
    }
}
