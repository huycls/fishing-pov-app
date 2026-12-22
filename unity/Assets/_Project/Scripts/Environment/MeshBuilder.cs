using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Dựng mesh low-poly bằng code. Mỗi tam giác có đỉnh riêng (không dùng chung) và 1 màu riêng
    /// -> mặt phẳng đơn sắc đúng chất low-poly. Màu lưu ở vertex color, alpha = độ lay theo gió.
    /// Shader LowPoly để Cull Off nên không cần quan tâm chiều quấn tam giác.
    /// </summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<int> _t = new List<int>();

        /// <summary>Ma trận áp lên mọi điểm thêm vào (dùng để xoay/dịch từng bộ phận).</summary>
        public Matrix4x4 Matrix = Matrix4x4.identity;
        /// <summary>Độ lay theo gió của các tam giác sắp thêm (0..1).</summary>
        public float Wind;
        /// <summary>Nếu > 0: độ lay tăng dần theo chiều cao (y sau khi biến đổi) tới mức này.</summary>
        public float WindHeight;

        public int VertexCount => _v.Count;

        private void AddVertex(Vector3 p, Color col)
        {
            var w = Matrix.MultiplyPoint3x4(p);
            col.a = WindHeight > 0f ? Wind * Mathf.Clamp01(w.y / WindHeight) : Wind;
            _v.Add(w);
            _c.Add(col);
            _t.Add(_v.Count - 1);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            AddVertex(a, col); AddVertex(b, col); AddVertex(c, col);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            Tri(a, b, c, col);
            Tri(a, c, d, col);
        }

        /// <summary>Lăng trụ/thân cây: đáy tâm a bán kính ra, đỉnh tâm b bán kính rb.</summary>
        public void Prism(Vector3 a, Vector3 b, float ra, float rb, int sides, Color col, bool capTop = true, bool capBottom = false,
            System.Random rng = null, float colorJitter = 0.06f)
        {
            var axis = (b - a).normalized;
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            var fwd = Vector3.Cross(side, axis);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var d0 = side * Mathf.Cos(a0) + fwd * Mathf.Sin(a0);
                var d1 = side * Mathf.Cos(a1) + fwd * Mathf.Sin(a1);
                var c = Jitter(col, rng, colorJitter);
                Quad(a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, c);
                if (capTop && rb > 0.0001f) Tri(b, b + d0 * rb, b + d1 * rb, Shade(c, 1.08f));
                if (capBottom && ra > 0.0001f) Tri(a, a + d1 * ra, a + d0 * ra, Shade(c, 0.85f));
            }
        }

        public void Cone(Vector3 baseCenter, Vector3 apex, float radius, int sides, Color col, System.Random rng = null, float colorJitter = 0.06f)
            => Prism(baseCenter, apex, radius, 0f, sides, col, false, true, rng, colorJitter);

        /// <summary>Khối tròn méo (tán cây, đá, mây). Đỉnh được xê dịch ngẫu nhiên cho tự nhiên.</summary>
        public void Blob(Vector3 center, Vector3 radii, int rings, int segs, float jitter, Color a, Color b, System.Random rng,
            float flattenBottom = 0f)
        {
            var grid = new Vector3[rings + 1, segs];
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s < segs; s++)
                {
                    float th = Mathf.PI * 2f * s / segs + (r % 2) * Mathf.PI / segs;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    float k = 1f + ((float)rng.NextDouble() - 0.5f) * 2f * jitter;
                    if (r == 0 || r == rings) k = 1f;
                    var p = Vector3.Scale(dir * k, radii);
                    if (flattenBottom > 0f && p.y < -radii.y * (1f - flattenBottom)) p.y = -radii.y * (1f - flattenBottom);
                    grid[r, s] = center + p;
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int s1 = (s + 1) % segs;
                    var p00 = grid[r, s]; var p01 = grid[r, s1]; var p10 = grid[r + 1, s]; var p11 = grid[r + 1, s1];
                    var c = Color.Lerp(a, b, (float)rng.NextDouble());
                    if (r > 0) Tri(p00, p01, p10, c);
                    c = Color.Lerp(a, b, (float)rng.NextDouble());
                    if (r < rings - 1) Tri(p01, p11, p10, c); // hàng cuối: p10 == p11 (cực dưới)
                }
        }

        public void Box(Vector3 center, Vector3 size, Color col, System.Random rng = null)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), Shade(Jitter(col, rng), 1.1f));   // trên
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), Shade(col, 0.8f));            // dưới
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), Jitter(col, rng));            // trước
            Quad(P(1, -1, 1), P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), Jitter(col, rng));                // sau
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), Shade(Jitter(col, rng), 0.95f)); // trái
            Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), Shade(Jitter(col, rng), 0.95f));    // phải
        }

        /// <summary>
        /// Hộp méo: 8 góc bị xê dịch ngẫu nhiên, mặt trên có thể thu nhỏ (topScale) -> phiến đá, tảng đá góc cạnh.
        /// jitter tính theo tỉ lệ cạnh nhỏ nhất.
        /// </summary>
        public void JitterBox(Vector3 center, Vector3 size, Quaternion rot, Color col, System.Random rng, float jitter = 0.15f, float topScale = 1f,
            Color? topColor = null)
        {
            var h = size * 0.5f;
            float j = Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * jitter;
            Vector3 C(float x, float y, float z)
            {
                float k = y > 0 ? topScale : 1f;
                var p = new Vector3(x * h.x * k, y * h.y, z * h.z * k);
                if (rng != null)
                    p += new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 2f * j;
                return center + rot * p;
            }
            // 0..3 đáy, 4..7 nóc (cùng thứ tự)
            var v = new[]
            {
                C(-1, -1, -1), C(1, -1, -1), C(1, -1, 1), C(-1, -1, 1),
                C(-1, 1, -1), C(1, 1, -1), C(1, 1, 1), C(-1, 1, 1)
            };
            var top = topColor ?? Shade(col, 1.12f);
            // Mặt nóc chia 2 tam giác với 2 sắc độ -> trông gãy khúc hơn
            Tri(v[4], v[5], v[6], Jitter(top, rng, 0.04f));
            Tri(v[4], v[6], v[7], Jitter(top, rng, 0.04f));
            Quad(v[0], v[3], v[2], v[1], Shade(col, 0.75f));
            for (int i = 0; i < 4; i++)
            {
                int i1 = (i + 1) % 4;
                var c = Jitter(Shade(col, i % 2 == 0 ? 1f : 0.92f), rng, 0.06f);
                Tri(v[i], v[i1], v[i1 + 4], c);
                Tri(v[i], v[i1 + 4], v[i + 4], Jitter(c, rng, 0.03f));
            }
        }

        /// <summary>Đĩa phẳng nằm ngang (lá sen...). notch = góc khuyết (độ).</summary>
        public void Disc(Vector3 center, float radius, int sides, Color col, float notchDeg = 0f, System.Random rng = null)
        {
            float start = notchDeg * Mathf.Deg2Rad * 0.5f;
            float span = Mathf.PI * 2f - notchDeg * Mathf.Deg2Rad;
            for (int i = 0; i < sides; i++)
            {
                float a0 = start + span * i / sides, a1 = start + span * (i + 1) / sides;
                Tri(center,
                    center + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius,
                    center + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius,
                    Jitter(col, rng, 0.05f));
            }
        }

        public void Append(MeshBuilder other)
        {
            int baseIdx = _v.Count;
            _v.AddRange(other._v);
            _c.AddRange(other._c);
            foreach (var i in other._t) _t.Add(baseIdx + i);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetColors(_c);
            m.SetTriangles(_t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ===== Màu =====
        public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        public static Color Jitter(Color c, System.Random rng, float amount = 0.06f)
        {
            if (rng == null || amount <= 0f) return c;
            float k = 1f + ((float)rng.NextDouble() - 0.5f) * 2f * amount;
            return Shade(c, k);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }
    }
}
