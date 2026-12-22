using System.Collections;
using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>Thỉnh thoảng một đàn chim bay ngang bầu trời (chỉ ban ngày).</summary>
    public class BirdFlock : MonoBehaviour
    {
        public Mesh birdMesh;
        public Material material;
        public Vector2 interval = new Vector2(15f, 35f);
        public Vector2 countRange = new Vector2(3, 8);
        public float speed = 9f;

        private void Start() => StartCoroutine(Loop());

        private IEnumerator Loop()
        {
            yield return new WaitForSeconds(Random.Range(3f, 8f));
            while (true)
            {
                var dnc = DayNightCycle.Instance;
                if (dnc == null || !dnc.IsNight) yield return Fly();
                yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
            }
        }

        private IEnumerator Fly()
        {
            int n = Random.Range((int)countRange.x, (int)countRange.y + 1);
            bool leftToRight = Random.value < 0.5f;
            float z = Random.Range(45f, 110f), y = Random.Range(18f, 32f);
            var start = new Vector3(leftToRight ? -130f : 130f, y, z);
            var dir = new Vector3(leftToRight ? 1f : -1f, Random.Range(-0.05f, 0.08f), Random.Range(-0.25f, 0.15f)).normalized;

            var birds = new Transform[n];
            var offsets = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Bird");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = birdMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // đội hình chữ V
                int row = (i + 1) / 2;
                float sideSign = i % 2 == 0 ? 1f : -1f;
                offsets[i] = new Vector3(0f, Random.Range(-0.5f, 0.5f), 0f) - dir * row * 2.2f + Vector3.Cross(Vector3.up, dir) * sideSign * row * 1.8f;
                go.transform.localScale = Vector3.one * 1.6f;
                birds[i] = go.transform;
            }

            float travelled = 0f, total = 280f;
            while (travelled < total)
            {
                travelled += speed * Time.deltaTime;
                for (int i = 0; i < n; i++)
                {
                    var t = birds[i];
                    t.position = start + dir * travelled + offsets[i];
                    t.rotation = Quaternion.LookRotation(dir);
                    float flap = Mathf.Sin(Time.time * 10f + i * 1.7f);
                    t.localScale = new Vector3(1.6f, 1.6f * (0.2f + flap * 1.4f), 1.6f);
                }
                yield return null;
            }
            foreach (var b in birds) if (b) Destroy(b.gameObject);
        }
    }
}
