using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Bộ mesh "low-poly MỊN": nhiều đa giác hơn, pháp tuyến mượt, mã chất liệu cho shader StylizedLit.
    /// Bật bằng LowPolyFactory.SmoothMode = true: các hàm cũ (Terrain, Tree, Rock...) tự chuyển sang bản mịn
    /// nên SceneBuilder không phải đổi chỗ gọi.
    /// </summary>
    public static partial class LowPolyFactory
    {
        /// <summary>true = đồ họa mịn chi tiết (mặc định), false = low-poly mặt phẳng như cũ.</summary>
        public static bool SmoothMode = true;

        public static Color LeafLight = new Color(0.48f, 0.82f, 0.3f);
        public static Color LeafDark = new Color(0.36f, 0.72f, 0.25f);

        private static float Sm(float a, float b, float x) => LakeShape.Smooth(a, b, x);

        // ================= ĐỊA HÌNH =================
        public static Mesh SmoothTerrain(int res = 170, float size = 280f)
        {
            var c = LakeShape.Center;
            float x0 = c.x - size / 2f, z0 = c.y - size / 2f, st = size / res;
            var H = new float[res + 1, res + 1];
            for (int i = 0; i <= res; i++)
                for (int j = 0; j <= res; j++)
                    H[i, j] = LakeShape.Height(x0 + i * st, z0 + j * st);

            var N = new Vector3[res + 1, res + 1];
            var C = new Color[res + 1, res + 1];
            for (int i = 0; i <= res; i++)
                for (int j = 0; j <= res; j++)
                {
                    float hx = H[Mathf.Min(res, i + 1), j] - H[Mathf.Max(0, i - 1), j];
                    float hz = H[i, Mathf.Min(res, j + 1)] - H[i, Mathf.Max(0, j - 1)];
                    var n = new Vector3(-hx, 2f * st, -hz).normalized;
                    N[i, j] = n;
                    float x = x0 + i * st, z = z0 + j * st, y = H[i, j];
                    float nn = Mathf.PerlinNoise(x * 0.07f, z * 0.07f);
                    var col = Color.Lerp(GrassA, GrassB, nn);
                    col = Color.Lerp(col, GrassHigh, Sm(5f, 16f, y) * (0.5f + nn * 0.5f));
                    col = Color.Lerp(col, Color.Lerp(RockColor, new Color(0.65f, 0.68f, 0.66f), nn), Sm(0.8f, 0.6f, n.y) * 0.85f);
                    col = Color.Lerp(col, Sand, Sm(0.55f, 0.15f, y));
                    col = Color.Lerp(col, Mud, Sm(-0.3f, -1.6f, y));
                    // tối nhẹ ở chỗ trũng (giả lập ambient occlusion)
                    float around = (H[Mathf.Max(0, i - 2), j] + H[Mathf.Min(res, i + 2), j] + H[i, Mathf.Max(0, j - 2)] + H[i, Mathf.Min(res, j + 2)]) / 4f;
                    C[i, j] = MeshBuilder.Shade(col, 0.85f + 0.15f * Sm(-2f, 3f, y - around + 1f));
                }

            // Lưới dùng chung đỉnh (không tách tam giác) -> ~29k đỉnh thay vì ~170k
            int W = res + 1;
            var verts = new Vector3[W * W];
            var norms = new Vector3[W * W];
            var cols = new Color[W * W];
            var uvs = new Vector2[W * W];
            for (int i = 0; i <= res; i++)
                for (int j = 0; j <= res; j++)
                {
                    int id = i * W + j;
                    verts[id] = new Vector3(x0 + i * st, H[i, j], z0 + j * st);
                    norms[id] = N[i, j];
                    cols[id] = C[i, j];
                    uvs[id] = new Vector2(SurfaceKind.Terrain, 0f);
                }
            var tris = new int[res * res * 6];
            int t = 0;
            for (int i = 0; i < res; i++)
                for (int j = 0; j < res; j++)
                {
                    int a0 = i * W + j, a1 = a0 + 1, b0 = a0 + W, b1 = b0 + 1;
                    tris[t++] = a0; tris[t++] = a1; tris[t++] = b1;
                    tris[t++] = a0; tris[t++] = b1; tris[t++] = b0;
                }
            var m = new Mesh { name = "Terrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = verts; m.normals = norms; m.colors = cols; m.uv = uvs; m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        // ================= CÂY =================
        private static Mesh SmoothTree(TreeKind kind, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            var b = new SmoothBuilder();

            if (kind == TreeKind.PineTiered || kind == TreeKind.Pine)
            {
                float h = R(4.5f, 8f);
                b.Tube(new Vector3(0, -0.2f, 0), new Vector3(0, h * 0.32f, 0), 0.24f * h / 6f, 0.15f * h / 6f, 10, Trunk, SurfaceKind.Wood, false);
                b.Wind = 0.45f;
                const int tiers = 6, n = 16;
                for (int i = 0; i < tiers; i++)
                {
                    float t = i / (float)(tiers - 1);
                    float yb = h * 0.2f + i * (h * 0.68f / tiers);
                    float rb = Mathf.Lerp(1.95f, 0.5f, t) * h / 6f * R(0.92f, 1.08f);
                    bool last = i == tiers - 1;
                    float yt = yb + h * (last ? 0.3f : 0.24f), rt = last ? 0f : rb * 0.18f;
                    float ao = Mathf.Lerp(0.72f, 1.05f, t);
                    var bot = new Vector3[n]; var top = new Vector3[n]; var nb = new Vector3[n]; var nt = new Vector3[n];
                    for (int s = 0; s < n; s++)
                    {
                        float a = s / (float)n * Mathf.PI * 2f + i * 0.4f;
                        bool tip = s % 2 == 0;
                        float rr = rb * (tip ? 1f : 0.86f), droop = tip ? 0.28f : 0.05f;
                        var dr = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        bot[s] = dr * rr + Vector3.up * (yb - droop);
                        top[s] = dr * rt + Vector3.up * yt;
                        float slope = (rr - rt) / (yt - yb + droop);
                        nb[s] = new Vector3(dr.x, slope, dr.z).normalized;
                        nt[s] = new Vector3(dr.x * 0.6f, slope + 0.4f, dr.z * 0.6f).normalized;
                    }
                    var apex = Vector3.up * yt;
                    var under = MeshBuilder.Shade(PineA, 0.45f);
                    for (int s = 0; s < n; s++)
                    {
                        int s1 = (s + 1) % n;
                        var cb = MeshBuilder.Shade(s % 2 == 0 ? PineA : PineB, ao * 0.92f);
                        var ct = MeshBuilder.Shade(PineB, ao * 1.08f);
                        if (last) b.Tri(bot[s], bot[s1], apex, nb[s], nb[s1], Vector3.up, cb, cb, ct, SurfaceKind.Leaf);
                        else
                        {
                            b.Tri(bot[s], bot[s1], top[s1], nb[s], nb[s1], nt[s1], cb, cb, ct, SurfaceKind.Leaf);
                            b.Tri(bot[s], top[s1], top[s], nb[s], nt[s1], nt[s], cb, ct, ct, SurfaceKind.Leaf);
                            b.Tri(apex, top[s], top[s1], Vector3.up, ct, SurfaceKind.Leaf);
                        }
                        b.Tri(Vector3.up * (yb + 0.35f), bot[s1], bot[s], Vector3.down, under, SurfaceKind.Leaf); // mặt dưới tối
                    }
                }
                return b.ToMesh("Tree_" + kind + "_" + seed);
            }

            if (kind == TreeKind.Lollipop || kind == TreeKind.Round || kind == TreeKind.Flame)
            {
                float h = R(1.6f, 2.6f) * (kind == TreeKind.Lollipop ? 1f : 1.3f);
                var top = new Vector3(R(-0.25f, 0.25f), h, R(-0.25f, 0.25f));
                b.Tube(new Vector3(0, -0.2f, 0), top, 0.13f, 0.07f, 8, Trunk, SurfaceKind.Wood, false);
                b.Tube(top + Vector3.down * 0.3f, top + new Vector3(0.5f, 0.3f, 0.2f), 0.05f, 0.03f, 6, Trunk, SurfaceKind.Wood);
                b.Wind = 1f;
                float r = R(0.9f, 1.4f) * (kind == TreeKind.Lollipop ? 1f : 1.3f);
                var la = kind == TreeKind.Flame ? new Color(0.98f, 0.5f, 0.22f) : LeafLight;
                var ld = kind == TreeKind.Flame ? new Color(0.9f, 0.3f, 0.18f) : LeafDark;
                int clumps = 1 + rng.Next(0, 3);
                for (int q = 0; q < clumps; q++)
                {
                    float rr = r * (q == 0 ? 1f : R(0.6f, 0.8f));
                    var cc = q == 0 ? top + Vector3.up * r * 0.7f : top + new Vector3(R(-0.6f, 0.6f) * r, r * R(0.3f, 0.9f), R(-0.6f, 0.6f) * r);
                    b.Lump(cc, new Vector3(rr, rr * 0.92f, rr), 12, 20, 0.22f, 2.2f, rng.Next(),
                        (p, nn, u) => MeshBuilder.Shade(Color.Lerp(ld, la, 0.35f + 0.65f * Mathf.Max(0f, nn.y)), 0.8f + 0.25f * (1f - u)), SurfaceKind.Leaf, 0.55f);
                }
                return b.ToMesh("Tree_" + kind + "_" + seed);
            }

            if (kind == TreeKind.Bush)
            {
                b.Wind = 0.5f;
                int n = rng.Next(2, 4);
                for (int i = 0; i < n; i++)
                {
                    float r = R(0.5f, 0.9f);
                    b.Lump(new Vector3(R(-0.5f, 0.5f), r * 0.45f, R(-0.5f, 0.5f)), new Vector3(r, r * 0.75f, r), 10, 16, 0.25f, 2.5f, rng.Next(),
                        (p, nn, u) => Color.Lerp(LeafDark, LeafLight, 0.3f + 0.7f * Mathf.Max(0f, nn.y)), SurfaceKind.Leaf, 0.4f);
                }
                return b.ToMesh("Tree_" + kind + "_" + seed);
            }
            return null; // các loại khác (dừa, tre) dùng bản phẳng
        }

        // ================= ĐÁ =================
        private static Mesh SmoothRock(int seed, float size)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            var col = MeshBuilder.Shade(RockColor, 0.85f + (float)rng.NextDouble() * 0.2f);
            var moss = new Color(0.43f, 0.61f, 0.27f);
            var rad = new Vector3(0.75f, 0.5f, 0.6f) * size;
            b.Lump(new Vector3(0, rad.y * 0.3f, 0), rad, 10, 16, 0.28f, 1.8f, seed % 9973,
                (p, n, u) => n.y > 0.75f && Noise.Value3(p.x * 2f, p.y * 2f, p.z * 2f) > 0.45f ? Color.Lerp(col, moss, 0.55f) : col, SurfaceKind.Rock, 0.5f);
            return b.ToMesh("Rock_" + seed);
        }

        /// <summary>Vách đá: phiến đá bo góc gồ ghề xếp bậc, đỉnh có thể phủ cỏ. Gốc ở chân vách, mặt chính hướng -Z.</summary>
        private static Mesh SmoothCliff(int seed, float width, float height, float depth)
        {
            var rng = new System.Random(seed);
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            var b = new SmoothBuilder();
            int layers = rng.Next(2, 5);
            float layerH = height / layers;
            for (int L = 0; L < layers; L++)
            {
                float y0 = L * layerH * 0.9f, back = L * depth * 0.2f, lw = width * (1f - L * 0.14f);
                int n = rng.Next(2, 5);
                float cursor = -lw / 2f + R(-0.5f, 0.5f);
                bool grassTop = L == layers - 1 && rng.NextDouble() < 0.5;
                for (int k = 0; k < n; k++)
                {
                    float w = lw / n * R(0.85f, 1.3f), sh = layerH * R(0.95f, 1.4f), sd = depth * R(0.6f, 1f) * (1f - L * 0.1f);
                    var center = new Vector3(cursor + w / 2f, y0 + sh / 2f, back + R(-0.25f, 0.25f) * depth * 0.3f);
                    var col = MeshBuilder.Shade(RockColor, R(0.9f, 1.1f));
                    b.Lump(center, new Vector3(w / 2f, sh / 2f, sd / 2f), 10, 20, 0.12f, 1.6f, rng.Next(),
                        (p, nn, u) => grassTop && nn.y > 0.6f ? Color.Lerp(col, GrassA, Sm(0.6f, 0.85f, nn.y)) : col, SurfaceKind.Rock, 1f, 0.22f);
                    cursor += w * R(0.82f, 0.98f);
                }
            }
            // vài tảng rơi ở chân vách
            int fallen = rng.Next(1, 4);
            for (int i = 0; i < fallen; i++)
            {
                float s = R(0.6f, 1.4f);
                var col = MeshBuilder.Shade(RockColor, R(0.85f, 1f));
                b.Lump(new Vector3(R(-width / 2f, width / 2f), s * 0.3f, -depth * R(0.55f, 0.9f)), new Vector3(s * 0.65f, s * 0.42f, s * 0.5f), 8, 14,
                    0.25f, 1.8f, rng.Next(), (p, nn, u) => col, SurfaceKind.Rock, 0.5f);
            }
            return b.ToMesh("Cliff_" + seed);
        }

        private static Mesh SmoothFlatStone(int seed)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            b.Lump(new Vector3(0, 0.05f, 0), new Vector3(R(0.3f, 0.48f), 0.08f, R(0.25f, 0.4f)), 6, 14, 0.15f, 2f, seed,
                (p, n, u) => Stone, SurfaceKind.Rock, 0.8f, 0.4f);
            return b.ToMesh("FlatStone_" + seed);
        }

        // ================= NÚI =================
        private static Mesh SmoothMountain(int seed, float height, float radius, bool snow)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            SmoothPeak(b, seed, Vector3.zero, height, radius, snow);
            int shoulders = rng.Next(1, 3);
            for (int i = 0; i < shoulders; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                var off = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius * (0.45f + (float)rng.NextDouble() * 0.3f);
                SmoothPeak(b, seed + 17 * (i + 1), off, height * (0.5f + (float)rng.NextDouble() * 0.25f), radius * 0.6f, false);
            }
            return b.ToMesh("Mountain_" + seed);
        }

        private static void SmoothPeak(SmoothBuilder b, int seed, Vector3 o, float height, float radius, bool snow)
        {
            float off = seed % 997;
            b.Surf(14, 28, (u, v) =>
            {
                float t = 1f - u, th = v * Mathf.PI * 2f;
                float rid = Mathf.Abs(Mathf.Sin(th * 5f + off)) * 0.12f + Noise.Fbm3(Mathf.Cos(th) * 2f + off, t * 3f, Mathf.Sin(th) * 2f) * 0.35f;
                float r = radius * u * (0.85f + rid);
                float y = u >= 1f ? -3f : height * Mathf.Pow(t, 1.05f) * (0.92f + 0.16f * Noise.Fbm3(th + off, t * 2f, 0f));
                return o + new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
            }, (p, n, u) =>
            {
                float t = Mathf.Clamp01(p.y / Mathf.Max(1f, height));
                var low = new Color(0.42f, 0.62f, 0.4f); var mid = new Color(0.6f, 0.64f, 0.68f);
                var high = snow ? new Color(0.95f, 0.96f, 0.98f) : new Color(0.72f, 0.75f, 0.79f);
                var c = t < 0.3f ? Color.Lerp(low, mid, t / 0.3f) : Color.Lerp(mid, high, Mathf.Pow((t - 0.3f) / 0.7f, 1.5f));
                if (snow) c = Color.Lerp(c, new Color(0.96f, 0.97f, 0.99f), Sm(0.55f, 0.75f, t) * Sm(0.3f, 0.7f, n.y));
                return c;
            }, SurfaceKind.Terrain, o + new Vector3(0, height * 0.3f, 0));
        }

        // ================= CẦU GỖ / HÀNG RÀO / KHÚC GỖ =================
        private static Mesh SmoothDock(float length, float width, float height, bool props, string name)
        {
            var rng = new System.Random(5);
            var b = new SmoothBuilder();
            int planks = Mathf.RoundToInt(length / 0.32f);
            for (int i = 0; i < planks; i++)
            {
                float z = -length * 0.55f + i * 0.32f;
                var col = Color.Lerp(Wood, MeshBuilder.Shade(Wood, 0.8f), (float)rng.NextDouble());
                b.Lump(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.05f, height, z), new Vector3(width / 2f, 0.045f, 0.145f), 6, 16, 0.04f, 2f, i * 13,
                    (p, n, u) => col, SurfaceKind.Wood, 1f, 0.18f);
            }
            float zEnd = -length * 0.55f + planks * 0.32f;
            for (float z = -length * 0.55f + 0.2f; z < zEnd; z += 2f)
                foreach (float x in new[] { -width * 0.45f, width * 0.45f })
                    b.Tube(new Vector3(x, -2.5f, z), new Vector3(x, height + 0.27f, z), 0.11f, 0.1f, 12, WoodDark, SurfaceKind.Wood);
            foreach (float x in new[] { -width * 0.45f, width * 0.45f })
                b.Tube(new Vector3(x, height - 0.08f, -length * 0.55f), new Vector3(x, height - 0.08f, zEnd), 0.06f, 0.06f, 8, WoodDark, SurfaceKind.Wood);
            if (props)
            {
                // xô cá + hộp đồ nghề
                var bucket = new Vector3(0.75f, height + 0.04f, 0.9f);
                b.Tube(bucket, bucket + Vector3.up * 0.35f, 0.17f, 0.21f, 16, new Color(0.3f, 0.5f, 0.72f), SurfaceKind.Plain, false);
                b.Tube(bucket + Vector3.up * 0.27f, bucket + Vector3.up * 0.28f, 0.2f, 0.2f, 16, new Color(0.25f, 0.5f, 0.6f), SurfaceKind.Plain);
                b.Lump(new Vector3(-0.7f, height + 0.15f, 0.6f), new Vector3(0.23f, 0.11f, 0.15f), 6, 14, 0.02f, 2f, 3,
                    (p, n, u) => new Color(0.75f, 0.25f, 0.2f), SurfaceKind.Plain, 1f, 0.2f);
            }
            return b.ToMesh(name);
        }

        private static Mesh SmoothFence(int seed, float length)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            var wood = new Color(0.55f, 0.37f, 0.24f);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = length * i / (posts - 1);
                float tilt = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                b.Tube(new Vector3(x, -0.1f, 0), new Vector3(x + tilt, 1.0f, 0), 0.08f, 0.07f, 10, MeshBuilder.Shade(wood, 0.9f), SurfaceKind.Wood);
            }
            foreach (float y in new[] { 0.38f, 0.78f })
                b.Tube(new Vector3(0, y, 0.08f), new Vector3(length, y, 0.08f), 0.045f, 0.045f, 8, wood, SurfaceKind.Wood);
            return b.ToMesh("Fence_" + seed);
        }

        private static Mesh SmoothLog(int seed)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            float len = 2.4f + (float)rng.NextDouble() * 1.4f, r = 0.22f + (float)rng.NextDouble() * 0.1f;
            var bark = new Color(0.4f, 0.28f, 0.19f);
            b.Tube(new Vector3(-len / 2, r, 0), new Vector3(len / 2, r * 0.95f, 0), r, r * 0.9f, 14, bark, SurfaceKind.Wood);
            b.Tube(new Vector3(len * 0.15f, r * 1.6f, 0), new Vector3(len * 0.25f, r * 2.6f, 0.2f), 0.06f, 0.03f, 6, bark, SurfaceKind.Wood);
            return b.ToMesh("Log_" + seed);
        }

        // ================= NHÀ GỖ =================
        /// <summary>Nhà gỗ: tường khúc gỗ tròn, mái ngói dày, ống khói đá, hiên, đống củi. Kích thước khớp CabinWindowGlow/CabinChimneyTop.</summary>
        private static Mesh SmoothCabin(int seed)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            float W = CabinW, D = CabinD, fy = CabinFloorY, top = CabinWallTop;

            b.Lump(new Vector3(0, fy / 2f - 0.1f, 0), new Vector3(W / 2f + 0.25f, (fy + 0.2f) / 2f, D / 2f + 0.25f), 6, 20, 0.1f, 3f, seed,
                (p, n, u) => Stone, SurfaceKind.Rock, 1f, 0.15f);

            int logs = Mathf.RoundToInt(CabinWallH / 0.3f);
            for (int k = 0; k < logs; k++)
            {
                float y = fy + 0.3f * (k + 0.5f);
                var c = MeshBuilder.Shade(k % 2 == 0 ? LogWallA : LogWallB, 0.95f + 0.1f * (float)rng.NextDouble());
                // khúc dọc 2 mặt dài, khúc ngang 2 mặt hồi (so le nửa khúc như nhà gỗ thật)
                b.Tube(new Vector3(-W / 2 - 0.25f, y, -D / 2), new Vector3(W / 2 + 0.25f, y, -D / 2), 0.155f, 0.155f, 10, c, SurfaceKind.LogWall);
                b.Tube(new Vector3(-W / 2 - 0.25f, y, D / 2), new Vector3(W / 2 + 0.25f, y, D / 2), 0.155f, 0.155f, 10, c, SurfaceKind.LogWall);
                b.Tube(new Vector3(-W / 2, y + 0.15f, -D / 2 - 0.25f), new Vector3(-W / 2, y + 0.15f, D / 2 + 0.25f), 0.155f, 0.155f, 10, c, SurfaceKind.LogWall);
                b.Tube(new Vector3(W / 2, y + 0.15f, -D / 2 - 0.25f), new Vector3(W / 2, y + 0.15f, D / 2 + 0.25f), 0.155f, 0.155f, 10, c, SurfaceKind.LogWall);
            }

            // Hồi nhà: các tấm ván ngang thu nhỏ dần lên nóc
            float ridgeY = top + 1.6f;
            foreach (float sx in new[] { -W / 2, W / 2 })
            {
                var nn = new Vector3(Mathf.Sign(sx), 0, 0);
                for (int k = 0; k < 5; k++)
                {
                    float ya = top + k * 0.32f, yb2 = ya + 0.32f;
                    float wa = (D / 2) * (1f - (ya - top) / 1.6f), wb = Mathf.Max(0f, (D / 2) * (1f - (yb2 - top) / 1.6f));
                    b.Quad(new Vector3(sx, ya, -wa), new Vector3(sx, ya, wa), new Vector3(sx, yb2, wb), new Vector3(sx, yb2, -wb), nn,
                        k % 2 == 0 ? LogWallA : LogWallB, SurfaceKind.LogWall);
                }
            }

            // Mái ngói (vân ngói vẽ bằng shader) + mép mái dày
            float o = 0.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                var eave = new Vector3(0, top - 0.3f, side * (D / 2 + o));
                var ridge = new Vector3(0, ridgeY + 0.12f, 0);
                var n = new Vector3(0, (D / 2 + o), side * (ridge.y - eave.y)).normalized;
                var A = new Vector3(-W / 2 - o, eave.y, eave.z); var B = new Vector3(W / 2 + o, eave.y, eave.z);
                var Cc = new Vector3(W / 2 + o, ridge.y, 0); var Dd = new Vector3(-W / 2 - o, ridge.y, 0);
                b.Quad(A, B, Cc, Dd, n, RoofColor, SurfaceKind.Roof);
                var lip = MeshBuilder.Shade(RoofColor, 0.6f);
                b.Quad(A + Vector3.down * 0.14f, B + Vector3.down * 0.14f, B, A, new Vector3(0, 0, side), lip, SurfaceKind.Wood);
                b.Quad(A + Vector3.down * 0.14f, B + Vector3.down * 0.14f, Cc + Vector3.down * 0.14f, Dd + Vector3.down * 0.14f, -n, lip, SurfaceKind.Wood);
            }
            b.Tube(new Vector3(-W / 2 - o - 0.1f, ridgeY + 0.18f, 0), new Vector3(W / 2 + o + 0.1f, ridgeY + 0.18f, 0), 0.14f, 0.14f, 10,
                MeshBuilder.Shade(RoofColor, 0.8f), SurfaceKind.Wood);

            // Cửa + kính cửa sổ (ban đêm có mesh phát sáng CabinWindowGlow đè lên) + bậu cửa
            float fz = -D / 2 - 0.16f;
            b.Quad(new Vector3(-0.45f, fy, fz), new Vector3(0.45f, fy, fz), new Vector3(0.45f, fy + 1.75f, fz), new Vector3(-0.45f, fy + 1.75f, fz),
                Vector3.back, new Color(0.29f, 0.17f, 0.1f), SurfaceKind.Wood);
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                b.Quad(new Vector3(x - 0.38f, fy + 0.95f, fz), new Vector3(x + 0.38f, fy + 0.95f, fz), new Vector3(x + 0.38f, fy + 1.6f, fz),
                    new Vector3(x - 0.38f, fy + 1.6f, fz), Vector3.back, new Color(0.3f, 0.4f, 0.46f), SurfaceKind.Plain);
                b.Tube(new Vector3(x - 0.48f, fy + 0.9f, fz - 0.03f), new Vector3(x + 0.48f, fy + 0.9f, fz - 0.03f), 0.06f, 0.06f, 8, LogWallB, SurfaceKind.Wood);
            }

            // Ống khói đá
            var ch = CabinChimneyTop;
            b.Lump(new Vector3(ch.x, ch.y - 1.3f, ch.z), new Vector3(0.34f, 1.35f, 0.34f), 8, 12, 0.12f, 4f, seed + 1,
                (p, n, u) => Stone, SurfaceKind.Rock, 1f, 0.2f);

            // Hiên + cột
            b.Lump(new Vector3(0, fy - 0.05f, -D / 2 - 0.85f), new Vector3(W * 0.35f, 0.06f, 0.65f), 6, 16, 0.03f, 2f, seed + 2,
                (p, n, u) => new Color(0.55f, 0.38f, 0.25f), SurfaceKind.Wood, 1f, 0.15f);
            foreach (float x in new[] { -W * 0.33f, W * 0.33f })
                b.Tube(new Vector3(x, fy, -D / 2 - 1.35f), new Vector3(x, top - 0.25f, -D / 2 - 1.35f), 0.08f, 0.08f, 10, LogWallB, SurfaceKind.Wood);

            // Đống củi
            for (int i = 0; i < 6; i++)
            {
                float y = 0.15f + (i / 3) * 0.26f, z = -0.8f + (i % 3) * 0.28f + (i / 3) * 0.14f;
                b.Tube(new Vector3(W / 2 + 0.45f, y, z), new Vector3(W / 2 + 1.35f, y, z), 0.13f, 0.13f, 10, new Color(0.62f, 0.45f, 0.3f), SurfaceKind.Wood);
            }
            return b.ToMesh("Cabin_" + seed);
        }

        // ================= CỎ / HOA / SÚNG / MÂY =================
        /// <summary>Khóm cỏ: lá cong 3 đốt, chuyển màu từ gốc tối ra ngọn sáng, kèm vài bông hoa nhỏ.</summary>
        private static Mesh SmoothGrassTuft(int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            var b = new SmoothBuilder { Wind = 1f, WindHeight = 1.1f };
            var baseC = new Color(0.25f, 0.54f, 0.17f);
            var tipC = new Color(0.62f, 0.89f, 0.34f);
            int blades = rng.Next(10, 15);
            float[] ts = { 0f, 0.4f, 0.75f, 1f };
            float[] ws = { 1f, 0.8f, 0.5f, 0f };
            for (int i = 0; i < blades; i++)
            {
                float a = R(0f, Mathf.PI * 2f), h = R(0.5f, 1.3f), r0 = R(0f, 0.3f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var side = new Vector3(-dir.z, 0, dir.x) * R(0.04f, 0.06f);
                var basePos = dir * r0;
                var nn = new Vector3(dir.x * 0.3f, 1f, dir.z * 0.3f).normalized;
                for (int q = 0; q < 3; q++)
                {
                    Vector3 P(int k) => basePos + dir * 0.4f * ts[k] * ts[k] + Vector3.up * h * ts[k];
                    Vector3 p0 = P(q), p1 = P(q + 1);
                    float w0 = ws[q], w1 = ws[q + 1];
                    Color c0 = Color.Lerp(baseC, tipC, q / 3f), c1 = Color.Lerp(baseC, tipC, (q + 1) / 3f);
                    Vector3 A = p0 - side * w0, Bp = p0 + side * w0, Cp = p1 + side * w1, Dp = p1 - side * w1;
                    b.Tri(A, Bp, Cp, nn, nn, nn, c0, c0, c1, SurfaceKind.Grass);
                    if (w1 > 0f) b.Tri(A, Cp, Dp, nn, nn, nn, c0, c1, c1, SurfaceKind.Grass);
                }
            }
            if (rng.NextDouble() < 0.4)
            {
                Color[] petals = { Color.white, new Color(1f, 0.82f, 0.25f), new Color(1f, 0.48f, 0.66f), new Color(0.7f, 0.55f, 1f) };
                var pc = petals[rng.Next(petals.Length)];
                for (int f = 0; f < 3; f++)
                {
                    var p = new Vector3(R(-0.4f, 0.4f), 0, R(-0.4f, 0.4f));
                    float fh = R(0.3f, 0.5f);
                    b.Tube(p, p + Vector3.up * fh, 0.012f, 0.012f, 4, baseC, SurfaceKind.Grass, false);
                    b.Lump(p + Vector3.up * (fh + 0.03f), new Vector3(0.07f, 0.05f, 0.07f), 5, 8, 0.1f, 3f, f, (pp, n2, u) => pc, SurfaceKind.Flower, 1f);
                }
            }
            return b.ToMesh("GrassTuft_" + seed);
        }

        private static Mesh SmoothLily(int seed, bool flower)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            float r = 0.45f + (float)rng.NextDouble() * 0.35f;
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a0 = 0.35f + i / (float)n * 5.6f, a1 = 0.35f + (i + 1) / (float)n * 5.6f;
                var c = Color.Lerp(new Color(0.25f, 0.54f, 0.24f), new Color(0.42f, 0.7f, 0.35f), (float)rng.NextDouble() * 0.6f);
                b.Tri(new Vector3(0, 0.025f, 0), new Vector3(Mathf.Cos(a0) * r, 0.02f, Mathf.Sin(a0) * r), new Vector3(Mathf.Cos(a1) * r, 0.02f, Mathf.Sin(a1) * r),
                    Vector3.up, Vector3.up, Vector3.up, MeshBuilder.Shade(c, 1.1f), c, c, SurfaceKind.Leaf);
            }
            if (flower)
                b.Lump(new Vector3(0.1f, 0.12f, 0), new Vector3(0.13f, 0.09f, 0.13f), 6, 10, 0.25f, 4f, seed % 91,
                    (p, n2, u) => Color.Lerp(new Color(1f, 0.6f, 0.75f), new Color(1f, 0.94f, 0.96f), u), SurfaceKind.Flower, 1f);
            return b.ToMesh("Lotus_" + seed);
        }

        private static Mesh SmoothCloud(int seed)
        {
            var rng = new System.Random(seed);
            var b = new SmoothBuilder();
            int n = rng.Next(4, 7);
            for (int i = 0; i < n; i++)
            {
                float r = 2.5f + (float)rng.NextDouble() * 2.5f;
                b.Lump(new Vector3(i * 3f - n * 1.5f, (float)rng.NextDouble() * 1.5f, (float)rng.NextDouble() * 2f), new Vector3(r, r * 0.72f, r * 0.85f),
                    8, 14, 0.15f, 1.5f, rng.Next(), (p, nn, u) => Color.Lerp(new Color(0.87f, 0.91f, 0.95f), Color.white, 0.5f + 0.5f * nn.y),
                    SurfaceKind.Cloud, 0.3f);
            }
            return b.ToMesh("Cloud_" + seed);
        }
    }
}
