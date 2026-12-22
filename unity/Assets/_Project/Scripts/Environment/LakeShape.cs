using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Hình dạng hồ + độ cao địa hình. Dùng chung cho: sinh mesh đất, rải cây/đá/sậy, chọn chỗ cá nhảy.
    /// Người chơi đứng ở gốc tọa độ (0,0,0) trên cầu gỗ, nhìn về +Z. Mặt nước ở y = 0.
    /// </summary>
    public static class LakeShape
    {
        public static Vector2 Center = new Vector2(0f, 50f);
        public static Vector2 Radii = new Vector2(72f, 50f);

        /// <summary>Khoảng cách chuẩn hóa tới tâm hồ: &lt;1 là nước, &gt;1 là đất. Bờ hồ được làm méo cho tự nhiên.</summary>
        public static float Dist(float x, float z)
        {
            float dx = (x - Center.x) / Radii.x, dz = (z - Center.y) / Radii.y;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            float ang = Mathf.Atan2(dz, dx);
            // giữ bờ phía người chơi (ang ≈ -90°) gần như cố định để cầu gỗ chạm bờ
            float wobbleMask = Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, -90f)) / 40f);
            float wobble = (Mathf.Sin(ang * 3f + 1.3f) * 0.06f + Mathf.Sin(ang * 7f) * 0.03f) * wobbleMask;
            return d * (1f + wobble);
        }

        public static bool IsWater(float x, float z, float margin = 0f) => Dist(x, z) < 1f - margin;

        // ===== Thung lũng kiểu núi rừng =====
        /// <summary>Độ dốc của đồi hai bên hồ (càng lớn thung lũng càng sâu).</summary>
        public static float HillSteepness = 15f;
        public static float HillNoise = 7f;

        /// <summary>Lòng suối: chảy từ chân thác (điểm cuối) ra hồ (điểm đầu).</summary>
        public static Vector2[] Stream =
        {
            new Vector2(10f, 97f), new Vector2(14f, 108f), new Vector2(11f, 120f), new Vector2(6f, 133f)
        };
        public static float StreamHalfWidth = 3.2f;
        public static float StreamBed = -0.75f;

        /// <summary>Vị trí thác nước (chân thác = điểm cuối suối, đỉnh thác lùi về phía sau).</summary>
        public static Vector2 WaterfallBase => Stream[Stream.Length - 1];
        public static Vector2 WaterfallTop => Stream[Stream.Length - 1] + new Vector2(-0.5f, 2.6f);

        /// <summary>Các khoảng đất được san phẳng (x, z, bán kính, độ cao) - dành cho làng.</summary>
        public static Vector4[] Flats = { new Vector4(-27f, 106f, 13f, 1.3f) };

        public static float Height(float x, float z)
        {
            float d = Dist(x, z);
            float under = -3.8f * (1f - Smooth(0.3f, 0.95f, d)) - 0.45f;
            float n1 = Mathf.PerlinNoise(x * 0.04f + 11f, z * 0.04f + 7f);
            float n2 = Mathf.PerlinNoise(x * 0.16f + 3f, z * 0.16f + 5f);
            float land = 0.3f
                         + Mathf.Max(0f, d - 1.05f) * HillSteepness
                         + n1 * HillNoise * Mathf.Clamp01((d - 1.12f) * 2f)
                         + n2 * 0.8f * Mathf.Clamp01((d - 1.05f) * 4f);
            // Phía sau lưng người chơi: đất bằng phẳng hơn
            if (z < 0f) land = Mathf.Lerp(land, 0.35f + n2 * 0.4f, Mathf.Clamp01(-z / 6f) * 0.7f);

            // San phẳng nền làng
            foreach (var f in Flats)
            {
                float r = Vector2.Distance(new Vector2(x, z), new Vector2(f.x, f.y));
                land = Mathf.Lerp(f.w + n2 * 0.25f, land, Smooth(f.z * 0.7f, f.z * 1.3f, r));
            }

            float h = Mathf.Lerp(under, land, Smooth(0.96f, 1.05f, d));

            // Khoét lòng suối (nước hồ ở y = 0 tự lấp đầy)
            float s = StreamDistance(x, z, out float along);
            if (along <= 1f)
            {
                float halfW = StreamHalfWidth * Mathf.Lerp(1.4f, 0.9f, Mathf.Clamp01(along));
                float carve = Smooth(halfW, halfW + 3.5f, s);
                float bed = StreamBed + n2 * 0.2f;
                if (h > bed) h = Mathf.Lerp(bed, h, carve);
            }
            return h;
        }

        /// <summary>Khoảng cách tới lòng suối; along = vị trí dọc suối 0 (cửa hồ) .. 1 (chân thác), = 2 nếu nằm phía sau chân thác.</summary>
        public static float StreamDistance(float x, float z, out float along)
        {
            var p = new Vector2(x, z);
            float best = float.MaxValue, total = 0f, acc = 0f, bestAlong = 2f;
            for (int i = 0; i < Stream.Length - 1; i++) total += Vector2.Distance(Stream[i], Stream[i + 1]);
            for (int i = 0; i < Stream.Length - 1; i++)
            {
                var a = Stream[i]; var b = Stream[i + 1];
                var ab = b - a;
                float len = ab.magnitude;
                float tRaw = Vector2.Dot(p - a, ab) / (len * len);
                float t = Mathf.Clamp01(tRaw);
                float dd = Vector2.Distance(p, a + ab * t);
                if (dd < best)
                {
                    best = dd;
                    bool beyondEnd = i == Stream.Length - 2 && tRaw > 1.02f; // phía sau chân thác: không khoét
                    bestAlong = beyondEnd ? 2f : (acc + len * t) / total;
                }
                acc += len;
            }
            along = bestAlong;
            return best;
        }

        /// <summary>Có nằm gần suối / làng / thác không (để không trồng cây đè lên).</summary>
        public static bool IsReserved(float x, float z, float margin = 4f)
        {
            if (StreamDistance(x, z, out _) < StreamHalfWidth + margin) return true;
            if (Vector2.Distance(new Vector2(x, z), WaterfallTop) < 6f + margin) return true;
            foreach (var f in Flats)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(f.x, f.y)) < f.z * 0.9f) return true;
            return false;
        }

        /// <summary>Một điểm ngẫu nhiên trong vùng có giá trị Dist nằm giữa [dMin, dMax].</summary>
        public static Vector3 RandomPoint(System.Random rng, float dMin, float dMax, float minZ = -999f)
        {
            for (int i = 0; i < 200; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(dMin, dMax, (float)rng.NextDouble());
                float x = Center.x + Mathf.Cos(ang) * Radii.x * r;
                float z = Center.y + Mathf.Sin(ang) * Radii.y * r;
                float d = Dist(x, z);
                if (d >= dMin && d <= dMax && z >= minZ) return new Vector3(x, Height(x, z), z);
            }
            return new Vector3(Center.x, 0f, Center.y);
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
