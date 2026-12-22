using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Sinh toàn bộ mesh low-poly của game bằng code (không cần model ngoài).
    /// Khi có model thật từ artist, chỉ việc thay MeshFilter tương ứng, logic không đổi.
    /// </summary>
    public static partial class LowPolyFactory
    {
        // ===== Bảng màu chung (chỉnh ở đây để đổi tông cả cảnh) =====
        // Tông núi rừng: cỏ xanh tươi, đỉnh đồi ngả vàng, đá xám xanh
        public static Color GrassA = new Color(0.44f, 0.8f, 0.24f);
        public static Color GrassB = new Color(0.34f, 0.7f, 0.2f);
        public static Color GrassHigh = new Color(0.62f, 0.7f, 0.32f);
        public static Color Sand = new Color(0.66f, 0.7f, 0.5f);
        public static Color Mud = new Color(0.42f, 0.5f, 0.42f);
        public static Color RockColor = new Color(0.57f, 0.61f, 0.64f);
        public static Color Dirt = new Color(0.5f, 0.55f, 0.52f);
        public static Color Trunk = new Color(0.4f, 0.27f, 0.19f);
        public static Color LeafA = new Color(0.42f, 0.76f, 0.28f);
        public static Color LeafB = new Color(0.3f, 0.64f, 0.22f);
        public static Color Wood = new Color(0.62f, 0.43f, 0.27f);
        public static Color WoodDark = new Color(0.42f, 0.29f, 0.19f);
        public static Color Thatch = new Color(0.82f, 0.66f, 0.38f);
        public static Color Skin = new Color(0.93f, 0.72f, 0.56f);

        // ================= ĐỊA HÌNH =================
        public static Mesh Terrain(int res = 128, float size = 280f)
        {
            if (SmoothMode) return SmoothTerrain(Mathf.Max(res, 170), size);
            var b = new MeshBuilder();
            var c = LakeShape.Center;
            float x0 = c.x - size / 2f, z0 = c.y - size / 2f, step = size / res;
            var h = new float[res + 1, res + 1];
            for (int i = 0; i <= res; i++)
                for (int j = 0; j <= res; j++)
                    h[i, j] = LakeShape.Height(x0 + i * step, z0 + j * step);

            Vector3 P(int i, int j) => new Vector3(x0 + i * step, h[i, j], z0 + j * step);
            for (int i = 0; i < res; i++)
                for (int j = 0; j < res; j++)
                {
                    var p00 = P(i, j); var p10 = P(i + 1, j); var p01 = P(i, j + 1); var p11 = P(i + 1, j + 1);
                    bool flip = ((i + j) & 1) == 0;
                    if (flip)
                    {
                        b.Tri(p00, p01, p11, TerrainColor(p00, p01, p11));
                        b.Tri(p00, p11, p10, TerrainColor(p00, p11, p10));
                    }
                    else
                    {
                        b.Tri(p00, p01, p10, TerrainColor(p00, p01, p10));
                        b.Tri(p01, p11, p10, TerrainColor(p01, p11, p10));
                    }
                }
            return b.ToMesh("Terrain");
        }

        private static Color TerrainColor(Vector3 a, Vector3 b, Vector3 c)
        {
            float y = (a.y + b.y + c.y) / 3f;
            var n = Vector3.Cross(b - a, c - a).normalized;
            float slope = Mathf.Abs(n.y);
            float noise = Mathf.PerlinNoise(a.x * 0.08f, a.z * 0.08f);
            float tiny = Mathf.PerlinNoise(a.x * 0.9f, a.z * 0.9f) * 0.08f - 0.04f;
            Color col;
            if (y < -1.4f) col = Mud;
            else if (y < 0.2f) col = Color.Lerp(Mud, Sand, Mathf.InverseLerp(-1.4f, 0.1f, y));
            else if (y < 0.4f) col = Color.Lerp(Sand, GrassA, 0.5f);
            else if (slope < 0.72f) col = Color.Lerp(Dirt, RockColor, noise);
            else if (y > 6f) col = Color.Lerp(GrassA, GrassHigh, Mathf.InverseLerp(6f, 16f, y) * (0.6f + noise * 0.4f));
            else col = Color.Lerp(GrassA, GrassB, noise);
            return MeshBuilder.Shade(col, 1f + tiny);
        }

        public static Mesh WaterGrid(int res = 70, float size = 190f, float zMin = -55f, float zMax = 150f)
        {
            // Lưới phẳng phủ cả hồ lẫn lòng suối; sóng do shader tạo. Lưới dày hơn ở gần người chơi sẽ đẹp hơn (TODO).
            var b = new MeshBuilder();
            var c = LakeShape.Center;
            float x0 = c.x - size / 2f, z0 = zMin, step = size / res;
            int resZ = Mathf.CeilToInt((zMax - zMin) / step);
            for (int i = 0; i < res; i++)
                for (int j = 0; j < resZ; j++)
                {
                    var p00 = new Vector3(x0 + i * step, 0, z0 + j * step);
                    var p10 = p00 + new Vector3(step, 0, 0);
                    var p01 = p00 + new Vector3(0, 0, step);
                    var p11 = p00 + new Vector3(step, 0, step);
                    b.Tri(p00, p01, p11, Color.white);
                    b.Tri(p00, p11, p10, Color.white);
                }
            return b.ToMesh("Water");
        }

        // ================= CÂY CỐI =================
        public enum TreeKind { Round, Flame, Pine, Palm, Bamboo, Bush, PineTiered, Lollipop }

        public static Mesh Tree(TreeKind kind, int seed)
        {
            if (SmoothMode) { var sm = SmoothTree(kind, seed); if (sm != null) return sm; }
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);

            switch (kind)
            {
                case TreeKind.PineTiered: BuildPineTiered(b, rng); break;
                case TreeKind.Lollipop: BuildLollipop(b, rng); break;
                case TreeKind.Round:
                case TreeKind.Flame:
                {
                    float hgt = R(2.2f, 3.4f);
                    var lean = new Vector3(R(-0.3f, 0.3f), hgt, R(-0.3f, 0.3f));
                    b.Prism(Vector3.zero, lean, R(0.18f, 0.26f), 0.12f, 6, Trunk, true, false, rng);
                    // 2 cành
                    b.Prism(lean * 0.7f, lean * 0.7f + new Vector3(R(0.6f, 1f), 0.9f, R(-0.3f, 0.3f)), 0.09f, 0.05f, 5, Trunk, true, false, rng);
                    b.Prism(lean * 0.75f, lean * 0.75f + new Vector3(R(-1f, -0.6f), 0.8f, R(-0.3f, 0.3f)), 0.09f, 0.05f, 5, Trunk, true, false, rng);
                    b.Wind = 1f;
                    var ca = kind == TreeKind.Flame ? new Color(0.95f, 0.36f, 0.2f) : LeafA;
                    var cb = kind == TreeKind.Flame ? new Color(0.98f, 0.55f, 0.22f) : LeafB;
                    int blobs = rng.Next(2, 4);
                    for (int i = 0; i < blobs; i++)
                    {
                        var off = new Vector3(R(-1f, 1f), R(0.3f, 1.2f), R(-1f, 1f));
                        float r = R(1.1f, 1.7f);
                        b.Blob(lean + off, new Vector3(r, r * 0.8f, r), 3, 6, 0.18f, ca, cb, rng, 0.3f);
                    }
                    break;
                }
                case TreeKind.Pine:
                {
                    float hgt = R(4f, 6.5f);
                    b.Prism(Vector3.zero, new Vector3(0, hgt * 0.3f, 0), 0.2f, 0.15f, 5, Trunk, false, false, rng);
                    b.Wind = 0.6f;
                    int layers = 3;
                    for (int i = 0; i < layers; i++)
                    {
                        float y = hgt * (0.22f + 0.22f * i);
                        float r = Mathf.Lerp(1.6f, 0.8f, i / (float)(layers - 1)) * R(0.9f, 1.1f);
                        b.Cone(new Vector3(0, y, 0), new Vector3(0, y + hgt * 0.4f, 0), r, 7,
                            Color.Lerp(new Color(0.18f, 0.42f, 0.3f), new Color(0.24f, 0.5f, 0.32f), (float)rng.NextDouble()), rng);
                    }
                    break;
                }
                case TreeKind.Palm:
                {
                    // thân cong
                    int segs = 6;
                    float hgt = R(5f, 7.5f);
                    var bend = new Vector3(R(-1.5f, 1.5f), 0, R(-1.5f, 1.5f));
                    Vector3 prev = Vector3.zero;
                    for (int i = 1; i <= segs; i++)
                    {
                        float t = i / (float)segs;
                        var p = new Vector3(0, hgt * t, 0) + bend * (t * t);
                        b.Prism(prev, p, Mathf.Lerp(0.22f, 0.14f, t - 1f / segs), Mathf.Lerp(0.22f, 0.14f, t), 6,
                            i % 2 == 0 ? Trunk : MeshBuilder.Shade(Trunk, 1.15f), false, false, rng);
                        prev = p;
                    }
                    var top = prev;
                    // dừa
                    for (int i = 0; i < 3; i++)
                        b.Blob(top + new Vector3(R(-0.2f, 0.2f), -0.25f, R(-0.2f, 0.2f)), Vector3.one * 0.16f, 2, 5, 0.1f,
                            new Color(0.4f, 0.5f, 0.2f), new Color(0.35f, 0.42f, 0.18f), rng);
                    // tàu lá rủ
                    b.Wind = 1f;
                    int fronds = 8;
                    for (int f = 0; f < fronds; f++)
                    {
                        float ang = f * Mathf.PI * 2f / fronds + R(-0.2f, 0.2f);
                        var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        var side = Vector3.Cross(Vector3.up, dir) * 0.35f;
                        float len = R(2.2f, 3f);
                        Vector3 p0 = top;
                        var col = Color.Lerp(new Color(0.34f, 0.66f, 0.26f), new Color(0.25f, 0.52f, 0.22f), (float)rng.NextDouble());
                        for (int s = 1; s <= 3; s++)
                        {
                            float t = s / 3f;
                            var p1 = top + dir * len * t + Vector3.up * (0.5f * t - 1.6f * t * t);
                            float w = (1f - t * 0.6f);
                            b.Quad(p0 - side * w, p0 + side * w, p1 + side * w * 0.7f, p1 - side * w * 0.7f, MeshBuilder.Shade(col, 1f - s * 0.06f));
                            p0 = p1;
                        }
                    }
                    break;
                }
                case TreeKind.Bamboo:
                {
                    int stalks = rng.Next(5, 9);
                    b.WindHeight = 6f;
                    b.Wind = 1f;
                    for (int i = 0; i < stalks; i++)
                    {
                        var basePos = new Vector3(R(-0.7f, 0.7f), 0, R(-0.7f, 0.7f));
                        float hgt = R(5f, 8f);
                        var topPos = basePos + new Vector3(R(-0.8f, 0.8f), hgt, R(-0.8f, 0.8f));
                        int nodes = 4;
                        for (int n = 0; n < nodes; n++)
                        {
                            var a = Vector3.Lerp(basePos, topPos, n / (float)nodes);
                            var c = Vector3.Lerp(basePos, topPos, (n + 1) / (float)nodes);
                            b.Prism(a, c, 0.07f, 0.065f, 5, n % 2 == 0 ? new Color(0.56f, 0.7f, 0.32f) : new Color(0.5f, 0.64f, 0.28f), false, false, rng);
                        }
                        b.Blob(topPos + Vector3.down * 0.6f, new Vector3(0.9f, 1.2f, 0.9f), 2, 5, 0.3f,
                            new Color(0.4f, 0.66f, 0.3f), new Color(0.3f, 0.55f, 0.25f), rng);
                        b.Blob(Vector3.Lerp(basePos, topPos, 0.7f), new Vector3(0.7f, 0.6f, 0.7f), 2, 5, 0.3f,
                            new Color(0.4f, 0.66f, 0.3f), new Color(0.3f, 0.55f, 0.25f), rng);
                    }
                    break;
                }
                case TreeKind.Bush:
                {
                    b.Wind = 0.5f;
                    int n = rng.Next(2, 4);
                    for (int i = 0; i < n; i++)
                    {
                        float r = R(0.5f, 0.9f);
                        b.Blob(new Vector3(R(-0.5f, 0.5f), r * 0.5f, R(-0.5f, 0.5f)), new Vector3(r, r * 0.75f, r), 3, 6, 0.2f,
                            LeafA, LeafB, rng, 0.4f);
                    }
                    if (rng.NextDouble() < 0.4) // hoa
                        for (int i = 0; i < 5; i++)
                            b.Blob(new Vector3(R(-0.7f, 0.7f), R(0.6f, 1.1f), R(-0.7f, 0.7f)), Vector3.one * 0.1f, 2, 4, 0f,
                                new Color(1f, 0.85f, 0.3f), new Color(1f, 0.6f, 0.7f), rng);
                    break;
                }
            }
            return b.ToMesh("Tree_" + kind + "_" + seed);
        }

        // ================= ĐÁ, SẬY, SEN =================
        /// <summary>Tảng đá góc cạnh (2-3 khối méo ghép lại).</summary>
        public static Mesh Rock(int seed, float size = 1f)
        {
            if (SmoothMode) return SmoothRock(seed, size);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            var main = new Vector3(R(1.1f, 1.6f), R(0.7f, 1.1f), R(0.9f, 1.3f)) * size;
            b.JitterBox(new Vector3(0, main.y * 0.35f, 0), main, Quaternion.Euler(R(-8, 8), R(0, 360), R(-8, 8)), RockColor, rng, 0.22f, 0.8f);
            int extra = rng.Next(1, 3);
            for (int k = 0; k < extra; k++)
            {
                var sz = main * R(0.45f, 0.7f);
                var off = new Vector3(R(-0.6f, 0.6f) * main.x, sz.y * 0.3f, R(-0.6f, 0.6f) * main.z);
                b.JitterBox(off, sz, Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10)), MeshBuilder.Shade(RockColor, R(0.88f, 1.05f)), rng, 0.25f, 0.75f);
            }
            return b.ToMesh("Rock_" + seed);
        }

        public static Mesh Reeds(int seed)
        {
            var rng = new System.Random(seed);
            var b = new MeshBuilder { Wind = 1f, WindHeight = 1.6f };
            int n = rng.Next(7, 13);
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3((float)rng.NextDouble() - 0.5f, 0, (float)rng.NextDouble() - 0.5f) * 1.2f;
                float hgt = 1.1f + (float)rng.NextDouble() * 1.1f;
                var tip = p + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, hgt, ((float)rng.NextDouble() - 0.5f) * 0.6f);
                var side = new Vector3(0.05f, 0, 0.03f);
                var col = Color.Lerp(new Color(0.45f, 0.62f, 0.28f), new Color(0.62f, 0.66f, 0.32f), (float)rng.NextDouble());
                b.Tri(p - side, p + side, tip, col);
                if (rng.NextDouble() < 0.45) // bông lau / bồn bồn
                {
                    var head = Vector3.Lerp(p, tip, 0.8f);
                    b.Prism(head, head + (tip - p).normalized * 0.28f, 0.05f, 0.04f, 5, new Color(0.5f, 0.33f, 0.2f), true, true, rng);
                }
            }
            return b.ToMesh("Reeds_" + seed);
        }

        public static Mesh Lotus(int seed, bool flower)
        {
            if (SmoothMode) return SmoothLily(seed, flower);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float r = 0.45f + (float)rng.NextDouble() * 0.35f;
            b.Disc(new Vector3(0, 0.02f, 0), r, 9, new Color(0.3f, 0.6f, 0.3f), 30f, rng);
            if (flower)
            {
                b.Wind = 0.3f;
                var pink = new Color(0.98f, 0.6f, 0.74f);
                var c = new Vector3(r * 0.2f, 0.05f, 0);
                b.Prism(c, c + Vector3.up * 0.3f, 0.025f, 0.025f, 4, new Color(0.35f, 0.55f, 0.3f), false);
                var top = c + Vector3.up * 0.3f;
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2f / 7f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var s = Vector3.Cross(Vector3.up, d) * 0.07f;
                    b.Tri(top - s, top + s, top + d * 0.14f + Vector3.up * 0.22f, MeshBuilder.Shade(pink, 0.9f + (i % 2) * 0.15f));
                }
                b.Blob(top + Vector3.up * 0.05f, Vector3.one * 0.05f, 2, 5, 0f, new Color(1f, 0.85f, 0.3f), new Color(0.95f, 0.75f, 0.2f), rng);
            }
            return b.ToMesh("Lotus_" + seed);
        }

        // ================= CÔNG TRÌNH =================
        /// <summary>Cầu gỗ người chơi đứng câu, chạy từ bờ (z&lt;0) ra mặt nước.</summary>
        public static Mesh Dock(float length = 8f, float width = 2.2f, float height = 0.45f, bool props = true, string name = "Dock")
        {
            if (SmoothMode) return SmoothDock(length, width, height, props, name);
            var rng = new System.Random(5);
            var b = new MeshBuilder();
            int planks = Mathf.RoundToInt(length / 0.32f);
            for (int i = 0; i < planks; i++)
            {
                float z = -length * 0.55f + i * 0.32f;
                var col = Color.Lerp(Wood, MeshBuilder.Shade(Wood, 0.8f), (float)rng.NextDouble());
                b.Box(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.05f, height, z), new Vector3(width, 0.08f, 0.29f), col, rng);
            }
            float zEnd = -length * 0.55f + planks * 0.32f;
            for (float z = -length * 0.55f + 0.2f; z < zEnd; z += 2f)
                foreach (float x in new[] { -width * 0.45f, width * 0.45f })
                    b.Prism(new Vector3(x, -2.5f, z), new Vector3(x, height + 0.25f, z), 0.1f, 0.09f, 6, WoodDark, true, false, rng);
            b.Box(new Vector3(-width * 0.45f, height - 0.08f, (zEnd - length * 0.55f) / 2f), new Vector3(0.12f, 0.1f, length), WoodDark, rng);
            b.Box(new Vector3(width * 0.45f, height - 0.08f, (zEnd - length * 0.55f) / 2f), new Vector3(0.12f, 0.1f, length), WoodDark, rng);
            if (!props) return b.ToMesh(name);
            // xô đựng cá + hộp đồ nghề
            var bucket = new Vector3(0.75f, height + 0.04f, 0.9f);
            b.Prism(bucket, bucket + Vector3.up * 0.35f, 0.17f, 0.21f, 8, new Color(0.3f, 0.5f, 0.72f), false, true, rng);
            b.Disc(bucket + Vector3.up * 0.28f, 0.19f, 8, new Color(0.25f, 0.5f, 0.6f));
            b.Box(new Vector3(-0.7f, height + 0.15f, 0.6f), new Vector3(0.45f, 0.22f, 0.3f), new Color(0.75f, 0.25f, 0.2f), rng);
            return b.ToMesh(name);
        }

        /// <summary>Nhà sàn mái tranh.</summary>
        public static Mesh StiltHouse(int seed)
        {
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float w = 4.5f, d = 3.5f, floorY = 1.4f, wallH = 1.8f;
            foreach (var px in new[] { -w / 2 + 0.2f, w / 2 - 0.2f })
                foreach (var pz in new[] { -d / 2 + 0.2f, d / 2 - 0.2f })
                    b.Prism(new Vector3(px, -1f, pz), new Vector3(px, floorY, pz), 0.12f, 0.12f, 5, WoodDark, false, false, rng);
            b.Box(new Vector3(0, floorY, 0), new Vector3(w + 0.6f, 0.15f, d + 0.6f), Wood, rng);
            b.Box(new Vector3(0, floorY + wallH / 2, 0), new Vector3(w, wallH, d), new Color(0.78f, 0.62f, 0.42f), rng);
            // cửa + cửa sổ (tối)
            var dark = new Color(0.2f, 0.14f, 0.1f);
            b.Quad(new Vector3(-0.4f, floorY + 0.05f, -d / 2 - 0.01f), new Vector3(0.4f, floorY + 0.05f, -d / 2 - 0.01f),
                   new Vector3(0.4f, floorY + 1.4f, -d / 2 - 0.01f), new Vector3(-0.4f, floorY + 1.4f, -d / 2 - 0.01f), dark);
            // mái tranh
            float roofY = floorY + wallH, ridge = roofY + 1.8f, over = 0.7f;
            var A = new Vector3(-w / 2 - over, roofY - 0.2f, -d / 2 - over);
            var B = new Vector3(w / 2 + over, roofY - 0.2f, -d / 2 - over);
            var C = new Vector3(w / 2 + over, roofY - 0.2f, d / 2 + over);
            var D = new Vector3(-w / 2 - over, roofY - 0.2f, d / 2 + over);
            var R1 = new Vector3(-w / 2 + 0.6f, ridge, 0);
            var R2 = new Vector3(w / 2 - 0.6f, ridge, 0);
            b.Quad(A, B, R2, R1, Thatch);
            b.Quad(D, R1, R2, C, MeshBuilder.Shade(Thatch, 0.9f));
            b.Tri(A, R1, D, MeshBuilder.Shade(Thatch, 0.85f));
            b.Tri(B, C, R2, MeshBuilder.Shade(Thatch, 0.85f));
            // cầu thang
            for (int i = 0; i < 4; i++)
                b.Box(new Vector3(0, floorY - 0.35f * (i + 1), -d / 2 - 0.5f - 0.3f * i), new Vector3(1f, 0.08f, 0.3f), Wood, rng);
            return b.ToMesh("StiltHouse_" + seed);
        }

        /// <summary>Ô cửa sổ phát sáng ban đêm (dùng material Unlit riêng, bật/tắt theo giờ).</summary>
        public static Mesh HouseWindowGlow()
        {
            var b = new MeshBuilder();
            float d = 3.5f, floorY = 1.4f;
            foreach (var x in new[] { -1.5f, 1.2f })
                b.Quad(new Vector3(x - 0.3f, floorY + 0.7f, -d / 2 - 0.02f), new Vector3(x + 0.3f, floorY + 0.7f, -d / 2 - 0.02f),
                       new Vector3(x + 0.3f, floorY + 1.25f, -d / 2 - 0.02f), new Vector3(x - 0.3f, floorY + 1.25f, -d / 2 - 0.02f), Color.white);
            return b.ToMesh("WindowGlow");
        }

        /// <summary>Thuyền nan có mui + người đội nón lá.</summary>
        public static Mesh Boat(int seed)
        {
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            float len = 4.2f, half = len / 2f;
            var hull = new Color(0.36f, 0.26f, 0.18f);
            // thân thuyền: 5 mặt cắt hình chữ V
            int sections = 6;
            Vector3[] prevL = null;
            for (int i = 0; i <= sections; i++)
            {
                float t = i / (float)sections;
                float z = Mathf.Lerp(-half, half, t);
                float wdt = Mathf.Sin(t * Mathf.PI) * 0.65f + 0.02f;
                float rise = Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 3f) * 0.35f;
                var ring = new[]
                {
                    new Vector3(-wdt, 0.35f + rise, z), new Vector3(-wdt * 0.6f, -0.05f, z),
                    new Vector3(0, -0.2f + rise * 0.5f, z), new Vector3(wdt * 0.6f, -0.05f, z), new Vector3(wdt, 0.35f + rise, z)
                };
                if (prevL != null)
                    for (int k = 0; k < 4; k++)
                        b.Quad(prevL[k], prevL[k + 1], ring[k + 1], ring[k], MeshBuilder.Jitter(hull, rng, 0.08f));
                prevL = ring;
            }
            // mui thuyền (vòm tre)
            var bambooC = new Color(0.72f, 0.58f, 0.36f);
            int arc = 6;
            for (int i = 0; i < arc; i++)
            {
                float a0 = Mathf.PI * i / arc, a1 = Mathf.PI * (i + 1) / arc;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.6f, 0.35f + Mathf.Sin(a0) * 0.7f, 0);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.6f, 0.35f + Mathf.Sin(a1) * 0.7f, 0);
                b.Quad(p0 + Vector3.back * 0.7f, p1 + Vector3.back * 0.7f, p1 + Vector3.forward * 0.5f, p0 + Vector3.forward * 0.5f,
                    MeshBuilder.Shade(bambooC, 0.85f + 0.05f * (i % 2)));
            }
            // người chèo + nón lá
            var bodyBase = new Vector3(0, 0.2f, half - 0.9f);
            b.Prism(bodyBase, bodyBase + Vector3.up * 0.75f, 0.2f, 0.16f, 6, new Color(0.25f, 0.35f, 0.55f), true, false, rng);
            b.Blob(bodyBase + Vector3.up * 0.95f, Vector3.one * 0.14f, 2, 6, 0f, Skin, MeshBuilder.Shade(Skin, 0.9f), rng);
            b.Cone(bodyBase + Vector3.up * 1.0f, bodyBase + Vector3.up * 1.32f, 0.38f, 10, new Color(0.95f, 0.88f, 0.65f), rng);
            // mái chèo
            b.Prism(bodyBase + new Vector3(0.15f, 0.6f, 0), bodyBase + new Vector3(0.9f, -0.6f, 0.6f), 0.03f, 0.03f, 4, Wood, false, false);
            b.Box(bodyBase + new Vector3(0.95f, -0.7f, 0.65f), new Vector3(0.05f, 0.4f, 0.18f), Wood);
            return b.ToMesh("Boat_" + seed);
        }

        /// <summary>Núi đỉnh nhọn, sườn đá xám, chân xanh, đỉnh cao có tuyết. Kèm 1-2 đỉnh phụ.</summary>
        public static Mesh Mountain(int seed, float height, float radius, bool snow = false)
        {
            if (SmoothMode) return SmoothMountain(seed, height, radius, snow);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            Peak(b, rng, Vector3.zero, height, radius, snow);
            int shoulders = rng.Next(1, 3);
            for (int i = 0; i < shoulders; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                var off = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius * (0.45f + (float)rng.NextDouble() * 0.3f);
                Peak(b, rng, off, height * (0.5f + (float)rng.NextDouble() * 0.25f), radius * 0.6f, false);
            }
            return b.ToMesh("Mountain_" + seed);
        }

        private static void Peak(MeshBuilder b, System.Random rng, Vector3 origin, float height, float radius, bool snow)
        {
            int sides = 6 + rng.Next(0, 2), rings = 2;
            var pts = new Vector3[rings + 1, sides];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    float t = r / (float)(rings + 1);
                    float ang = s * Mathf.PI * 2f / sides + (float)rng.NextDouble() * 0.35f;
                    float rad = radius * (1f - t) * (0.75f + (float)rng.NextDouble() * 0.45f);
                    float y = r == 0 ? -3f : height * t * (0.85f + (float)rng.NextDouble() * 0.3f);
                    pts[r, s] = origin + new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                }
            var peak = origin + new Vector3(((float)rng.NextDouble() - 0.5f) * radius * 0.25f, height, ((float)rng.NextDouble() - 0.5f) * radius * 0.25f);
            var low = new Color(0.42f, 0.62f, 0.4f);
            var mid = new Color(0.6f, 0.64f, 0.68f);
            var high = snow ? new Color(0.93f, 0.95f, 0.98f) : new Color(0.72f, 0.75f, 0.79f);
            Color ByH(float y)
            {
                float t = Mathf.Clamp01(y / Mathf.Max(1f, height));
                return t < 0.3f ? Color.Lerp(low, mid, t / 0.3f) : Color.Lerp(mid, high, Mathf.Pow((t - 0.3f) / 0.7f, 1.5f));
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides;
                    var a = pts[r, s]; var c = pts[r, s1]; var d = pts[r + 1, s]; var e = pts[r + 1, s1];
                    b.Tri(a, c, d, MeshBuilder.Jitter(ByH((a.y + c.y + d.y) / 3f), rng, 0.07f));
                    b.Tri(c, e, d, MeshBuilder.Jitter(ByH((c.y + e.y + d.y) / 3f), rng, 0.07f));
                }
            for (int s = 0; s < sides; s++)
            {
                var a = pts[rings, s]; var c = pts[rings, (s + 1) % sides];
                b.Tri(a, c, peak, MeshBuilder.Jitter(ByH((a.y + c.y + peak.y) / 3f), rng, 0.07f));
            }
        }

        public static Mesh Cloud(int seed)
        {
            if (SmoothMode) return SmoothCloud(seed);
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            int n = rng.Next(3, 6);
            for (int i = 0; i < n; i++)
            {
                float r = 2.5f + (float)rng.NextDouble() * 2.5f;
                b.Blob(new Vector3(i * 3.2f - n * 1.6f, (float)rng.NextDouble() * 1.5f, (float)rng.NextDouble() * 2f), new Vector3(r, r * 0.7f, r * 0.8f),
                    3, 6, 0.15f, Color.white, new Color(0.9f, 0.93f, 0.97f), rng, 0.45f);
            }
            return b.ToMesh("Cloud_" + seed);
        }

        // ================= ĐỘNG VẬT =================
        public static Mesh Bird()
        {
            var b = new MeshBuilder();
            var c = new Color(0.15f, 0.15f, 0.2f);
            b.Tri(new Vector3(0, 0, 0.25f), new Vector3(0, 0, -0.2f), new Vector3(-0.7f, 0.15f, -0.05f), c);
            b.Tri(new Vector3(0, 0, 0.25f), new Vector3(0, 0, -0.2f), new Vector3(0.7f, 0.15f, -0.05f), c);
            return b.ToMesh("Bird");
        }

        public static Mesh JumpFish()
        {
            var b = new MeshBuilder();
            var top = new Color(0.35f, 0.45f, 0.5f);
            var belly = new Color(0.85f, 0.88f, 0.9f);
            Vector3 nose = new Vector3(0, 0, 0.35f), tail = new Vector3(0, 0, -0.3f);
            Vector3 up = new Vector3(0, 0.12f, 0), dn = new Vector3(0, -0.1f, 0), l = new Vector3(-0.07f, 0, 0), r = new Vector3(0.07f, 0, 0);
            b.Tri(nose, up, l, top); b.Tri(nose, r, up, top); b.Tri(nose, l, dn, belly); b.Tri(nose, dn, r, belly);
            b.Tri(tail, l, up, top); b.Tri(tail, up, r, top); b.Tri(tail, dn, l, belly); b.Tri(tail, r, dn, belly);
            b.Tri(tail, tail + new Vector3(0, 0.15f, -0.15f), tail + new Vector3(0, -0.15f, -0.15f), top);
            return b.ToMesh("JumpFish");
        }

        // ================= TAY + CẦN (POV) =================
        public static Mesh Hand(bool right)
        {
            var rng = new System.Random(right ? 1 : 2);
            var b = new MeshBuilder();
            b.Blob(Vector3.zero, new Vector3(0.05f, 0.045f, 0.075f), 3, 6, 0.08f, Skin, MeshBuilder.Shade(Skin, 0.92f), rng);
            // 4 ngón cuộn quanh cán
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(right ? 0.035f : -0.035f, 0.01f, 0.05f - i * 0.028f);
                b.Blob(p + new Vector3(right ? 0.02f : -0.02f, 0.02f, 0), new Vector3(0.017f, 0.022f, 0.014f), 2, 5, 0f, Skin, MeshBuilder.Shade(Skin, 0.9f), rng);
            }
            // ngón cái
            b.Blob(new Vector3(right ? -0.03f : 0.03f, 0.035f, 0.04f), new Vector3(0.016f, 0.016f, 0.03f), 2, 5, 0f, Skin, Skin, rng);
            return b.ToMesh(right ? "HandR" : "HandL");
        }

        public static Mesh Sleeve()
        {
            var b = new MeshBuilder();
            var shirt = new Color(0.28f, 0.42f, 0.62f);
            b.Prism(Vector3.zero, new Vector3(0, 0.45f, 0), 0.075f, 0.065f, 7, shirt, true, true);
            b.Prism(new Vector3(0, 0.45f, 0), new Vector3(0, 0.5f, 0), 0.065f, 0.058f, 7, Skin, true, false);
            return b.ToMesh("Sleeve");
        }

        /// <summary>Cần câu dọc trục +Y, cán ở gốc tọa độ. Trả về chiều dài qua out.</summary>
        public static Mesh Rod(out float length)
        {
            length = 2.4f;
            var b = new MeshBuilder();
            var cork = new Color(0.72f, 0.55f, 0.36f);
            var blank = new Color(0.12f, 0.14f, 0.18f);
            b.Prism(new Vector3(0, -0.25f, 0), new Vector3(0, 0.2f, 0), 0.022f, 0.02f, 7, cork, true, true);
            b.Prism(new Vector3(0, 0.2f, 0), new Vector3(0, length, 0), 0.013f, 0.004f, 6, blank, true, false);
            // khoen dẫn dây
            for (int i = 1; i <= 5; i++)
            {
                float y = 0.2f + (length - 0.2f) * i / 6f;
                b.Prism(new Vector3(0, y, 0), new Vector3(0, y, 0.035f), 0.004f, 0.004f, 4, new Color(0.75f, 0.75f, 0.8f), false);
            }
            // máy cuộn
            var reelC = new Color(0.78f, 0.3f, 0.2f);
            var reelPos = new Vector3(0, 0.1f, -0.05f);
            b.Prism(new Vector3(0, 0.08f, -0.005f), reelPos, 0.008f, 0.008f, 4, new Color(0.6f, 0.6f, 0.65f), false);
            b.Prism(reelPos + new Vector3(-0.035f, 0, 0), reelPos + new Vector3(0.035f, 0, 0), 0.045f, 0.045f, 10, reelC, true, true);
            b.Prism(reelPos + new Vector3(0.035f, 0, 0), reelPos + new Vector3(0.06f, 0, 0), 0.012f, 0.012f, 6, new Color(0.6f, 0.6f, 0.65f), true, false);
            b.Box(reelPos + new Vector3(0.065f, -0.03f, 0), new Vector3(0.012f, 0.07f, 0.012f), new Color(0.2f, 0.2f, 0.22f));
            return b.ToMesh("Rod");
        }

        public static Mesh Bobber()
        {
            var b = new MeshBuilder();
            b.Cone(new Vector3(0, 0.005f, 0), new Vector3(0, 0.09f, 0), 0.05f, 8, new Color(0.95f, 0.22f, 0.15f));
            b.Cone(new Vector3(0, 0.005f, 0), new Vector3(0, -0.07f, 0), 0.05f, 8, Color.white);
            b.Prism(new Vector3(0, 0.08f, 0), new Vector3(0, 0.2f, 0), 0.006f, 0.006f, 4, new Color(1f, 0.85f, 0.2f), true);
            return b.ToMesh("Bobber");
        }
    }
}
