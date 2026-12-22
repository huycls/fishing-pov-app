using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Bộ mesh phong cách núi rừng: thông nhiều tầng, cây tán tròn nhỏ, vách đá khối, đá bước, khúc gỗ,
    /// khóm cỏ cao, nhà gỗ ván, hàng rào, thác nước.
    /// </summary>
    public static partial class LowPolyFactory
    {
        public static Color PineA = new Color(0.22f, 0.56f, 0.26f);
        public static Color PineB = new Color(0.28f, 0.66f, 0.3f);
        public static Color LogWallA = new Color(0.6f, 0.34f, 0.22f);
        public static Color LogWallB = new Color(0.52f, 0.29f, 0.19f);
        public static Color RoofColor = new Color(0.36f, 0.21f, 0.16f);
        public static Color Stone = new Color(0.66f, 0.68f, 0.68f);

        // ================= CÂY =================
        /// <summary>Thông nhiều tầng "váy", mép dưới mỗi tầng rủ xuống thành răng cưa.</summary>
        private static void BuildPineTiered(MeshBuilder b, System.Random rng)
        {
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            float h = R(4.5f, 8f);
            b.Prism(Vector3.zero, new Vector3(0, h * 0.32f, 0), 0.22f * h / 6f, 0.15f * h / 6f, 6, Trunk, false, false, rng);

            b.Wind = 0.45f;
            int tiers = h > 6.5f ? 5 : 4;
            int sides = 7;
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)(tiers - 1);
                float yBot = h * 0.2f + i * (h * 0.66f / tiers);
                float tierH = h * 0.34f;
                float rBot = Mathf.Lerp(1.9f, 0.6f, t) * h / 6f * R(0.92f, 1.08f);
                bool last = i == tiers - 1;
                float rTop = last ? 0f : rBot * 0.22f;
                float yTop = yBot + tierH * (last ? 1.15f : 1f);
                float rot = R(0f, Mathf.PI * 2f);

                var bot = new Vector3[sides];
                var top = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = rot + s * Mathf.PI * 2f / sides;
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    bool tip = s % 2 == 0;
                    bot[s] = dir * rBot * (tip ? 1f : 0.84f) + Vector3.up * (yBot - (tip ? 0.22f : 0f));
                    top[s] = dir * rTop + Vector3.up * yTop;
                }
                var apex = Vector3.up * yTop;
                float dark = Mathf.Lerp(0.88f, 1.05f, t);
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides;
                    var col = MeshBuilder.Shade(s % 2 == 0 ? PineA : PineB, dark);
                    if (last) b.Tri(bot[s], bot[s1], apex, col);
                    else
                    {
                        b.Quad(bot[s], bot[s1], top[s1], top[s], col);
                        b.Tri(apex, top[s], top[s1], MeshBuilder.Shade(col, 1.1f));
                    }
                    b.Tri(Vector3.up * (yBot + 0.3f), bot[s1], bot[s], MeshBuilder.Shade(PineA, 0.6f)); // mặt dưới
                }
            }
        }

        /// <summary>Cây tán tròn nhỏ dạng "kẹo mút".</summary>
        private static void BuildLollipop(MeshBuilder b, System.Random rng)
        {
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            float h = R(1.6f, 2.6f);
            var top = new Vector3(R(-0.25f, 0.25f), h, R(-0.25f, 0.25f));
            b.Prism(Vector3.zero, top, 0.1f, 0.06f, 5, Trunk, true, false, rng);
            b.Wind = 1f;
            float r = R(0.9f, 1.4f);
            var ca = new Color(0.48f, 0.82f, 0.3f);
            var cb = new Color(0.38f, 0.72f, 0.25f);
            b.Blob(top + Vector3.up * r * 0.7f, new Vector3(r, r * 0.95f, r), 2, 5, 0.12f, ca, cb, rng);
            if (rng.NextDouble() < 0.35)
                b.Blob(top + new Vector3(R(-0.6f, 0.6f), r * 0.3f, R(-0.6f, 0.6f)), Vector3.one * r * 0.6f, 2, 5, 0.12f, ca, cb, rng);
        }

        // ================= ĐÁ =================
        /// <summary>
        /// Vách đá khối: các phiến đá lớn góc cạnh xếp chồng thành bậc, lùi dần về sau.
        /// Gốc tọa độ ở chân vách, mặt chính hướng -Z.
        /// </summary>
        public static Mesh RockCliff(int seed, float width, float height, float depth)
        {
            if (SmoothMode) return SmoothCliff(seed, width, height, depth);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);

            int layers = rng.Next(2, 5);
            float layerH = height / layers;
            for (int L = 0; L < layers; L++)
            {
                float y0 = L * layerH * 0.9f;
                float back = L * depth * 0.2f;
                float lw = width * (1f - L * 0.14f);
                int n = rng.Next(2, 5);
                float cursor = -lw / 2f + R(-0.5f, 0.5f);
                for (int k = 0; k < n; k++)
                {
                    float w = lw / n * R(0.85f, 1.3f);
                    float sh = layerH * R(0.95f, 1.4f);
                    float sd = depth * R(0.6f, 1f) * (1f - L * 0.1f);
                    var center = new Vector3(cursor + w / 2f, y0 + sh / 2f, back + R(-0.25f, 0.25f) * depth * 0.3f);
                    var rot = Quaternion.Euler(R(-3f, 3f), R(-9f, 9f), R(-4f, 4f));
                    var col = MeshBuilder.Shade(RockColor, R(0.86f, 1.08f));
                    Color? topCol = L == layers - 1 && rng.NextDouble() < 0.5
                        ? MeshBuilder.Shade(GrassA, R(0.9f, 1.05f))            // rêu/cỏ trên đỉnh vách
                        : (Color?)MeshBuilder.Shade(col, 1.15f);
                    b.JitterBox(center, new Vector3(w, sh, sd), rot, col, rng, 0.09f, R(0.84f, 0.96f), topCol);
                    cursor += w * R(0.82f, 0.98f);
                }
            }
            // vài tảng rơi ở chân vách
            int fallen = rng.Next(1, 4);
            for (int i = 0; i < fallen; i++)
            {
                float s = R(0.6f, 1.4f);
                b.JitterBox(new Vector3(R(-width / 2f, width / 2f), s * 0.35f, -depth * R(0.55f, 0.9f)), new Vector3(s * 1.3f, s * 0.8f, s),
                    Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10)), MeshBuilder.Shade(RockColor, R(0.85f, 1f)), rng, 0.2f, 0.8f);
            }
            return b.ToMesh("Cliff_" + seed);
        }

        /// <summary>Phiến đá phẳng để lát lối đi.</summary>
        public static Mesh FlatStone(int seed)
        {
            if (SmoothMode) return SmoothFlatStone(seed);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            b.JitterBox(new Vector3(0, 0.05f, 0), new Vector3(R(0.6f, 0.95f), 0.16f, R(0.5f, 0.8f)), Quaternion.Euler(0, R(0, 360), 0),
                Stone, rng, 0.15f, 0.88f);
            return b.ToMesh("FlatStone_" + seed);
        }

        /// <summary>Khúc gỗ đổ nằm ngang.</summary>
        public static Mesh Log(int seed)
        {
            if (SmoothMode) return SmoothLog(seed);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float len = 2.4f + (float)rng.NextDouble() * 1.4f, r = 0.22f + (float)rng.NextDouble() * 0.1f;
            var bark = new Color(0.4f, 0.28f, 0.19f);
            b.Prism(new Vector3(-len / 2, r, 0), new Vector3(len / 2, r * 0.95f, 0), r, r * 0.9f, 7, bark, false, false, rng);
            var ring = new Color(0.82f, 0.66f, 0.45f);
            b.Matrix = Matrix4x4.TRS(new Vector3(len / 2 + 0.001f, r * 0.95f, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
            b.Disc(Vector3.zero, r * 0.9f, 7, ring);
            b.Matrix = Matrix4x4.TRS(new Vector3(-len / 2 - 0.001f, r, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
            b.Disc(Vector3.zero, r, 7, ring);
            b.Matrix = Matrix4x4.identity;
            // mấu cành
            b.Prism(new Vector3(len * 0.15f, r * 1.6f, 0), new Vector3(len * 0.25f, r * 2.6f, 0.2f), 0.06f, 0.03f, 5, bark, true, false);
            return b.ToMesh("Log_" + seed);
        }

        // ================= CỎ =================
        /// <summary>Khóm cỏ cao lá dẹt, uốn cong, lay theo gió.</summary>
        public static Mesh GrassTuft(int seed)
        {
            if (SmoothMode) return SmoothGrassTuft(seed);
            var rng = new System.Random(seed);
            var b = new MeshBuilder { Wind = 1f, WindHeight = 1.1f };
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            int n = rng.Next(7, 13);
            var baseCol = new Color(0.3f, 0.62f, 0.2f);
            var tipCol = new Color(0.56f, 0.86f, 0.3f);
            for (int i = 0; i < n; i++)
            {
                float a = R(0, Mathf.PI * 2f);
                var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(0f, 0.35f);
                float h = R(0.5f, 1.25f);
                var lean = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(0.15f, 0.45f);
                var side = Vector3.Cross(Vector3.up, lean.normalized);
                var mid = p + lean * 0.4f + Vector3.up * h * 0.55f;
                var tip = p + lean + Vector3.up * h;
                float w0 = R(0.06f, 0.1f), w1 = w0 * 0.65f;
                var shade = R(0.9f, 1.08f);
                b.Quad(p - side * w0, p + side * w0, mid + side * w1, mid - side * w1, MeshBuilder.Shade(baseCol, shade));
                b.Tri(mid - side * w1, mid + side * w1, tip, MeshBuilder.Shade(tipCol, shade));
            }
            return b.ToMesh("GrassTuft_" + seed);
        }

        // ================= NHÀ GỖ =================
        private const float CabinW = 5f, CabinD = 4f, CabinWallH = 2.4f, CabinFloorY = 0.3f;
        private static float CabinWallTop => CabinFloorY + CabinWallH;

        /// <summary>Đỉnh ống khói (tọa độ local của nhà) - để đặt khói.</summary>
        public static Vector3 CabinChimneyTop => new Vector3(CabinW * 0.3f, CabinWallTop + 2.05f, CabinD * 0.15f);

        /// <summary>Nhà gỗ ván nâu đỏ, mái dốc, ống khói đá, hiên trước, đống củi. Cửa hướng -Z.</summary>
        public static Mesh Cabin(int seed)
        {
            if (SmoothMode) return SmoothCabin(seed);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float W = CabinW, D = CabinD, top = CabinWallTop, fy = CabinFloorY;

            b.Box(new Vector3(0, fy / 2f - 0.1f, 0), new Vector3(W + 0.4f, fy + 0.2f, D + 0.4f), Stone, rng); // móng đá

            int logs = Mathf.RoundToInt(CabinWallH / 0.3f);
            for (int k = 0; k < logs; k++)
            {
                float y = fy + 0.3f * (k + 0.5f);
                var c = k % 2 == 0 ? LogWallA : LogWallB;
                b.Box(new Vector3(0, y, -D / 2), new Vector3(W + 0.35f, 0.28f, 0.28f), c, rng);
                b.Box(new Vector3(0, y, D / 2), new Vector3(W + 0.35f, 0.28f, 0.28f), c, rng);
                b.Box(new Vector3(-W / 2, y, 0), new Vector3(0.28f, 0.28f, D + 0.35f), MeshBuilder.Shade(c, 0.95f), rng);
                b.Box(new Vector3(W / 2, y, 0), new Vector3(0.28f, 0.28f, D + 0.35f), MeshBuilder.Shade(c, 0.95f), rng);
            }

            // Hồi nhà (tam giác 2 đầu)
            float ridgeY = top + 1.6f;
            foreach (float x in new[] { -W / 2, W / 2 })
                b.Tri(new Vector3(x, top, -D / 2), new Vector3(x, top, D / 2), new Vector3(x, ridgeY, 0), LogWallB);

            // Mái ván: chia dải để có vân
            float o = 0.55f;
            int strips = 6;
            for (int side = -1; side <= 1; side += 2)
            {
                var eave = new Vector3(0, top - 0.3f, side * (D / 2 + o));
                var ridge = new Vector3(0, ridgeY + 0.12f, 0);
                for (int k = 0; k < strips; k++)
                {
                    float x0 = -W / 2 - o + (W + 2 * o) * k / strips;
                    float x1 = -W / 2 - o + (W + 2 * o) * (k + 1) / strips;
                    var col = MeshBuilder.Shade(RoofColor, k % 2 == 0 ? 1f : 0.88f);
                    b.Quad(new Vector3(x0, eave.y, eave.z), new Vector3(x1, eave.y, eave.z), new Vector3(x1, ridge.y, 0), new Vector3(x0, ridge.y, 0), col);
                    // độ dày mái
                    b.Quad(new Vector3(x0, eave.y, eave.z), new Vector3(x1, eave.y, eave.z), new Vector3(x1, eave.y - 0.12f, eave.z), new Vector3(x0, eave.y - 0.12f, eave.z),
                        MeshBuilder.Shade(RoofColor, 0.7f));
                }
            }
            b.Box(new Vector3(0, ridgeY + 0.15f, 0), new Vector3(W + 2 * o, 0.12f, 0.25f), MeshBuilder.Shade(RoofColor, 0.8f)); // nóc

            // Cửa + cửa sổ (ban ngày nhìn tối, ban đêm có mesh phát sáng đè lên)
            var doorC = new Color(0.28f, 0.17f, 0.11f);
            float fz = -D / 2 - 0.15f;
            b.Quad(new Vector3(-0.45f, fy, fz), new Vector3(0.45f, fy, fz), new Vector3(0.45f, fy + 1.75f, fz), new Vector3(-0.45f, fy + 1.75f, fz), doorC);
            var winC = new Color(0.3f, 0.38f, 0.44f);
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                b.Quad(new Vector3(x - 0.38f, fy + 0.95f, fz), new Vector3(x + 0.38f, fy + 0.95f, fz), new Vector3(x + 0.38f, fy + 1.6f, fz), new Vector3(x - 0.38f, fy + 1.6f, fz), winC);
                b.Box(new Vector3(x, fy + 0.9f, fz - 0.04f), new Vector3(0.95f, 0.08f, 0.12f), LogWallB); // bậu cửa
            }

            // Ống khói đá
            var ch = CabinChimneyTop;
            b.JitterBox(new Vector3(ch.x, (top + ch.y) / 2f, ch.z), new Vector3(0.65f, ch.y - top + 0.3f, 0.65f), Quaternion.identity, Stone, rng, 0.04f, 0.92f);

            // Hiên trước + 2 cột
            b.Box(new Vector3(0, fy - 0.05f, -D / 2 - 0.85f), new Vector3(W * 0.7f, 0.12f, 1.3f), new Color(0.55f, 0.38f, 0.25f), rng);
            foreach (float x in new[] { -W * 0.33f, W * 0.33f })
                b.Prism(new Vector3(x, fy, -D / 2 - 1.35f), new Vector3(x, top - 0.25f, -D / 2 - 1.35f), 0.08f, 0.08f, 5, LogWallB, true, false, rng);

            // Đống củi bên hông
            for (int i = 0; i < 6; i++)
            {
                float y = 0.15f + (i / 3) * 0.26f;
                float z = -0.8f + (i % 3) * 0.28f + (i / 3) * 0.14f;
                b.Prism(new Vector3(W / 2 + 0.45f, y, z), new Vector3(W / 2 + 1.35f, y, z), 0.13f, 0.13f, 6, new Color(0.62f, 0.45f, 0.3f), true, true, rng);
            }
            return b.ToMesh("Cabin_" + seed);
        }

        /// <summary>Ô cửa sổ phát sáng của nhà gỗ (bật ban đêm).</summary>
        public static Mesh CabinWindowGlow()
        {
            var b = new MeshBuilder();
            float fz = -CabinD / 2 - 0.17f, fy = CabinFloorY;
            foreach (float x in new[] { -1.6f, 1.6f })
                b.Quad(new Vector3(x - 0.36f, fy + 0.97f, fz), new Vector3(x + 0.36f, fy + 0.97f, fz),
                       new Vector3(x + 0.36f, fy + 1.58f, fz), new Vector3(x - 0.36f, fy + 1.58f, fz), Color.white);
            return b.ToMesh("CabinWindowGlow");
        }

        /// <summary>Hàng rào gỗ chạy dọc trục +X, dài `length` mét.</summary>
        public static Mesh Fence(int seed, float length)
        {
            if (SmoothMode) return SmoothFence(seed, length);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            var wood = new Color(0.55f, 0.37f, 0.24f);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = length * i / (posts - 1);
                b.JitterBox(new Vector3(x, 0.45f, 0), new Vector3(0.14f, 1.1f, 0.14f), Quaternion.Euler(0, 0, ((float)rng.NextDouble() - 0.5f) * 6f),
                    MeshBuilder.Shade(wood, 0.9f), rng, 0.05f, 0.85f);
            }
            foreach (float y in new[] { 0.38f, 0.78f })
                b.Box(new Vector3(length / 2, y, 0.08f), new Vector3(length, 0.08f, 0.06f), wood, rng);
            return b.ToMesh("Fence_" + seed);
        }

        // ================= THÁC NƯỚC =================
        /// <summary>
        /// Dải thác từ `top` xuống `bottom` (tọa độ world), phình ra phía trước rồi rơi nhanh dần.
        /// Màu/chuyển động do shader Waterfall vẽ.
        /// </summary>
        public static Mesh Waterfall(Vector3 top, Vector3 bottom, float width, int segments = 12)
        {
            var b = new MeshBuilder();
            var fwd = new Vector3(bottom.x - top.x, 0, bottom.z - top.z);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.back;
            fwd.Normalize();
            var side = Vector3.Cross(Vector3.up, fwd);
            Vector3 P(float t, float s)
            {
                var flat = Vector3.Lerp(new Vector3(top.x, 0, top.z), new Vector3(bottom.x, 0, bottom.z), Mathf.Sqrt(t));
                float y = Mathf.Lerp(top.y, bottom.y, t * t * 0.6f + t * 0.4f);
                float w = width * (1f + t * 0.45f) * 0.5f;
                return flat + Vector3.up * y + fwd * Mathf.Sin(t * Mathf.PI) * 0.6f + side * s * w;
            }
            int cols = 3;
            for (int i = 0; i < segments; i++)
                for (int c = 0; c < cols; c++)
                {
                    float t0 = i / (float)segments, t1 = (i + 1) / (float)segments;
                    float s0 = -1f + 2f * c / cols, s1 = -1f + 2f * (c + 1) / cols;
                    b.Quad(P(t0, s0), P(t0, s1), P(t1, s1), P(t1, s0), Color.white);
                }
            return b.ToMesh("Waterfall");
        }
    }
}
