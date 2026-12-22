using System.Collections;
using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Cá thỉnh thoảng nhảy lên khỏi mặt hồ: tạo cảm giác hồ "có sự sống" và gợi ý chỗ có cá.
    /// </summary>
    public class FishJumper : MonoBehaviour
    {
        public Mesh fishMesh;
        public Material material;
        public ParticleSystem splash;
        public Vector2 interval = new Vector2(5f, 14f);
        [Tooltip("Vùng nhảy theo LakeShape.Dist (0 = tâm hồ, 1 = bờ)")]
        public Vector2 distRange = new Vector2(0.15f, 0.8f);
        public float minZ = 10f;

        private Transform _fish;
        private System.Random _rng;

        private void Start()
        {
            _rng = new System.Random();
            var go = new GameObject("JumpingFish");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = fishMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            _fish = go.transform;
            go.SetActive(false);
            StartCoroutine(Loop());
        }

        private IEnumerator Loop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
                yield return Jump();
            }
        }

        private IEnumerator Jump()
        {
            var p = LakeShape.RandomPoint(_rng, distRange.x, distRange.y, minZ);
            p.y = WaterSurface.HeightAt(p.x, p.z);
            float ang = Random.Range(0f, 360f);
            var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
            float len = Random.Range(1.2f, 2.6f), height = Random.Range(0.6f, 1.4f), dur = Random.Range(0.6f, 0.9f);
            float scale = Random.Range(1.2f, 2.2f);

            _fish.gameObject.SetActive(true);
            _fish.localScale = Vector3.one * scale;
            Splash(p);
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                var pos = p + dir * len * t + Vector3.up * (Mathf.Sin(t * Mathf.PI) * height - 0.1f);
                var vel = dir * len + Vector3.up * Mathf.Cos(t * Mathf.PI) * height * Mathf.PI;
                _fish.position = pos;
                _fish.rotation = Quaternion.LookRotation(vel.normalized) * Quaternion.Euler(0, 0, Mathf.Sin(t * 30f) * 15f);
                yield return null;
            }
            var end = p + dir * len;
            end.y = WaterSurface.HeightAt(end.x, end.z);
            Splash(end);
            _fish.gameObject.SetActive(false);
        }

        private void Splash(Vector3 at)
        {
            WaterRipples.Emit(at);
            if (splash != null)
            {
                splash.transform.position = at;
                splash.Emit(14);
            }
        }
    }
}
