using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishingPOV.Environment
{
    /// <summary>Mã chất liệu, ghi vào UV0.x của từng đỉnh. Shader StylizedLit vẽ vân bề mặt theo mã này.</summary>
    public static class SurfaceKind
    {
        public const float Plain = 0, Cloud = 2, Wood = 3, Leaf = 4, Rock = 5, Roof = 6, LogWall = 7, Grass = 9, Flower = 10, Terrain = 11;
    }

    /// <summary>
    /// Dựng mesh MỊN: mỗi đỉnh có pháp tuyến riêng (tính từ lưới tham số) -> đổ bóng mượt thay vì mặt gãy.
    /// Màu ở vertex color (alpha = độ lay theo gió), mã chất liệu ở UV0.x.
    /// </summary>
    public class SmoothBuilder
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _t = new List<int>();

        public Matrix4x4 Matrix = Matrix4x4.identity;
        public float Wind;
        public float WindHeight;

        public delegate Vector3 SurfFn(float u, float v);
        public delegate Color ColFn(Vector3 p, Vector3 n, float u);

        private void V(Vector3 p, Vector3 n, Color col, float kind)
        {
            var w = Matrix.MultiplyPoint3x4(p);
            col.a = WindHeight > 0f ? Wind * Mathf.Clamp01(w.y / WindHeight) : Wind;
            _v.Add(w);
            _n.Add(Matrix.MultiplyVector(n).normalized);
            _c.Add(col);
            _uv.Add(new Vector2(kind, 0f));
            _t.Add(_v.Count - 1);
        }

        public void Tri(Vector3 p, Vector3 q, Vector3 r, Vector3 np, Vector3 nq, Vector3 nr, Color cp, Color cq, Color cr, float kind)
        {
            V(p, np, cp, kind); V(q, nq, cq, kind); V(r, nr, cr, kind);
        }

        public void Tri(Vector3 p, Vector3 q, Vector3 r, Vector3 n, Color c, float kind) => Tri(p, q, r, n, n, n, c, c, c, kind);

        public void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 n, Color c, float kind)
        {
            Tri(p, q, r, n, c, kind);
            Tri(p, r, s, n, c, kind);
        }

        /// <summary>
        /// Mặt tham số khép kín: f(u, v) với u 0..1 (cực trên -> cực dưới), v 0..1 vòng quanh.
        /// Pháp tuyến tính từ lưới; center != null -> lật pháp tuyến cho hướng ra ngoài.
        /// </summary>
        public void Surf(int rings, int segs, SurfFn f, ColFn col, float kind, Vector3? center)
        {
            var G = new Vector3[rings + 1, segs];
            var N = new Vector3[rings + 1, segs];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < segs; s++)
                    G[r, s] = f(r / (float)rings, s / (float)segs);

            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int s0 = (s - 1 + segs) % segs, s1 = (s + 1) % segs, ra = Mathf.Max(0, r - 1), rb = Mathf.Min(rings, r + 1);
                    var n = Vector3.Cross(G[r, s1] - G[r, s0], G[rb, s] - G[ra, s]);
                    if (r == 0 || r == rings || n.sqrMagnitude < 1e-10f)
                    {
                        // tại cực: pháp tuyến từ tâm vòng kế bên ra điểm cực
                        int rr = r == 0 ? 1 : rings - 1;
                        var m = Vector3.zero;
                        for (int q = 0; q < segs; q++) m += G[rr, q];
                        m /= segs;
                        n = G[r, s] - m;
                        if (n.sqrMagnitude < 1e-8f) n = r == 0 ? Vector3.up : Vector3.down;
                    }
                    n.Normalize();
                    if (center.HasValue && Vector3.Dot(n, G[r, s] - center.Value) < 0f) n = -n;
                    N[r, s] = n;
                }

            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int s1 = (s + 1) % segs;
                    float u0 = r / (float)rings, u1 = (r + 1) / (float)rings;
                    Color C(int rr, int ss, float u) => col(G[rr, ss], N[rr, ss], u);
                    Tri(G[r, s], G[r, s1], G[r + 1, s], N[r, s], N[r, s1], N[r + 1, s], C(r, s, u0), C(r, s1, u0), C(r + 1, s, u1), kind);
                    Tri(G[r, s1], G[r + 1, s1], G[r + 1, s], N[r, s1], N[r + 1, s1], N[r + 1, s], C(r, s1, u0), C(r + 1, s1, u1), C(r + 1, s, u1), kind);
                }
        }

        /// <summary>
        /// Khối tròn gồ ghề (tán cây, đá, mây, ván gỗ bo góc).
        /// amp/freq: độ gồ ghề bằng nhiễu 3D; flat: phần đáy bị ép phẳng; box &gt; 0: bo thành hình hộp (0.15-0.3).
        /// </summary>
        public void Lump(Vector3 c, Vector3 rad, int rings, int segs, float amp, float freq, int seed, ColFn col, float kind,
            float flat = 0.45f, float box = 0f)
        {
            float off = seed % 1000;
            Surf(rings, segs, (u, v) =>
            {
                float ph = u * Mathf.PI, th = v * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th));
                if (box > 0f) d = new Vector3(SPow(d.x, box), SPow(d.y, box), SPow(d.z, box));
                float nz = 1f + amp * (Noise.Fbm3(d.x * freq + off, d.y * freq, d.z * freq) - 0.5f) * 2f;
                float y = d.y * rad.y * nz;
                float floor = -rad.y * flat;
                if (y < floor) y = floor + (y - floor) * 0.15f;
                return c + new Vector3(d.x * rad.x * nz, y, d.z * rad.z * nz);
            }, col, kind, c);
        }

        /// <summary>Ống tròn từ a tới b (thân cây, khúc gỗ, cột, thanh rào).</summary>
        public void Tube(Vector3 a, Vector3 b, float ra, float rb, int segs, Color col, float kind, bool caps = true)
        {
            var ax = (b - a).normalized;
            var t1 = Vector3.Cross(ax, Mathf.Abs(ax.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var t2 = Vector3.Cross(ax, t1);
            var capCol = MeshBuilder.Shade(col, 1.15f);
            for (int i = 0; i < segs; i++)
            {
                float a0 = i / (float)segs * Mathf.PI * 2f, a1 = (i + 1) / (float)segs * Mathf.PI * 2f;
                var d0 = t1 * Mathf.Cos(a0) + t2 * Mathf.Sin(a0);
                var d1 = t1 * Mathf.Cos(a1) + t2 * Mathf.Sin(a1);
                Vector3 p0 = a + d0 * ra, p1 = a + d1 * ra, q0 = b + d0 * rb, q1 = b + d1 * rb;
                Tri(p0, p1, q1, d0, d1, d1, col, col, col, kind);
                Tri(p0, q1, q0, d0, d1, d0, col, col, col, kind);
                if (caps)
                {
                    Tri(b, q0, q1, ax, capCol, kind);
                    Tri(a, p1, p0, -ax, capCol, kind);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetColors(_c);
            m.SetUVs(0, _uv);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }

        private static float SPow(float x, float e) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e);
    }

    /// <summary>Nhiễu giá trị 2D/3D tất định (giống bản xem thử WebGL).</summary>
    public static class Noise
    {
        private static float H3(int x, int y, int z)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 1440662683;
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                return ((uint)(h ^ (int)((uint)h >> 16))) / 4294967296f;
            }
        }

        public static float Value3(float x, float y, float z)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
            float xf = x - xi, yf = y - yi, zf = z - zi;
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf), w = zf * zf * (3 - 2 * zf);
            float L(float a, float b, float t) => a + (b - a) * t;
            float C(int i, int j, int k) => H3(xi + i, yi + j, zi + k);
            return L(L(L(C(0, 0, 0), C(1, 0, 0), u), L(C(0, 1, 0), C(1, 1, 0), u), v),
                     L(L(C(0, 0, 1), C(1, 0, 1), u), L(C(0, 1, 1), C(1, 1, 1), u), v), w);
        }

        public static float Fbm3(float x, float y, float z)
            => Value3(x, y, z) * 0.6f + Value3(x * 2.1f, y * 2.1f, z * 2.1f) * 0.3f + Value3(x * 4.3f, y * 4.3f, z * 4.3f) * 0.1f;
    }
}
