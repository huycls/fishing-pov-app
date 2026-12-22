using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>Vật nổi trên mặt nước (lá sen, thuyền...): nhấp nhô và nghiêng theo sóng.</summary>
    public class Floater : MonoBehaviour
    {
        public float heightOffset = 0f;
        [Range(0f, 1f)] public float tiltAmount = 0.6f;
        public float spinSpeed = 0f; // độ/giây, lá sen xoay rất chậm

        private float _yaw;

        private void Start() => _yaw = transform.eulerAngles.y;

        private void Update()
        {
            var p = transform.position;
            p.y = WaterSurface.HeightAt(p.x, p.z) + heightOffset;
            transform.position = p;
            _yaw += spinSpeed * Time.deltaTime;
            var n = Vector3.Slerp(Vector3.up, WaterSurface.NormalAt(p.x, p.z), tiltAmount);
            transform.rotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, _yaw, 0f);
        }
    }
}
