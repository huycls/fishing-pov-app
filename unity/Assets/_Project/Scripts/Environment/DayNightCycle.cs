using System;
using System.Collections.Generic;
using FishingPOV.Data;
using FishingPOV.Fishing;
using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Ngày/đêm theo GIỜ THẬT của điện thoại (mặc định), đồng bộ với logic loài cá theo giờ.
    /// Điều khiển: hướng + màu nắng/trăng, màu bầu trời, sương mù, ánh sáng môi trường, sao.
    /// Trong Editor có thể chọn Fixed (cố định 1 giờ) hoặc Accelerated (tua nhanh) để xem thử.
    /// </summary>
    [ExecuteAlways]
    public class DayNightCycle : MonoBehaviour
    {
        public enum Mode { RealClock, Fixed, Accelerated }

        [Serializable]
        public struct SkyKey
        {
            [Range(0, 24)] public float hour;
            public Color top, horizon, light, ambient;
            public float lightIntensity;
        }

        public Mode mode = Mode.RealClock;
        [Range(0, 24)] public float fixedHour = 16.5f;
        [Tooltip("Accelerated: số giờ game trôi qua mỗi giây thật")]
        public float hoursPerSecond = 0.5f;

        public Light sun;
        public Material skyMaterial;
        public List<SkyKey> keys = new List<SkyKey>();

        public static DayNightCycle Instance { get; private set; }
        public float Hour { get; private set; }
        public bool IsNight { get; private set; }
        public event Action<bool> OnNightChanged;

        private static readonly int AmbientId = Shader.PropertyToID("_FP_Ambient");
        private static readonly int SunDirId = Shader.PropertyToID("_FP_SunDir");
        private static readonly int NightId = Shader.PropertyToID("_FP_Night");

        private void OnEnable()
        {
            Instance = this;
            if (keys == null || keys.Count == 0) keys = DefaultKeys();
            if (mode == Mode.Accelerated) Hour = fixedHour;
            // Cho logic câu cá dùng cùng giờ với cảnh (quan trọng khi test bằng Fixed/Accelerated)
            TimeOfDayUtil.HourOverride = () => Hour;
            Apply();
        }

        private void OnDisable()
        {
            if (Instance == this) { Instance = null; TimeOfDayUtil.HourOverride = null; }
        }

        private void Reset() => keys = DefaultKeys();

        private void Update() => Apply();

        private void Apply()
        {
            switch (mode)
            {
                case Mode.RealClock: var now = DateTime.Now; Hour = now.Hour + now.Minute / 60f + now.Second / 3600f; break;
                case Mode.Fixed: Hour = fixedHour; break;
                case Mode.Accelerated: Hour = Mathf.Repeat(Hour + Time.deltaTime * hoursPerSecond, 24f); break;
            }

            var k = Sample(Hour);
            bool dayBody = Hour >= 6f && Hour < 18.6f;

            // Hướng nắng/trăng: buổi sáng nắng chiếu từ sau lưng, chiều tà mặt trời lặn phía trước mặt hồ
            float elev, yaw;
            if (dayBody)
            {
                float t = (Hour - 6f) / 12.6f;
                elev = Mathf.Sin(t * Mathf.PI) * 62f + 4f;
                yaw = Mathf.Lerp(20f, 165f, t);
            }
            else
            {
                float t = Mathf.Repeat(Hour - 18.6f, 24f) / 11.4f;
                elev = Mathf.Sin(t * Mathf.PI) * 45f + 6f;
                yaw = Mathf.Lerp(150f, 210f, t);
            }

            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(elev, yaw, 0f);
                sun.color = k.light;
                sun.intensity = k.lightIntensity;
                sun.shadowStrength = dayBody ? 0.8f : 0.4f;
                Shader.SetGlobalVector(SunDirId, -sun.transform.forward);
            }

            float night = Hour >= 19f || Hour < 5f ? 1f
                : Hour >= 18f ? Hour - 18f
                : Hour < 6f ? 1f - (Hour - 5f) : 0f;
            Shader.SetGlobalFloat(NightId, night);
            Shader.SetGlobalColor(AmbientId, k.ambient);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = k.ambient;
            RenderSettings.fogColor = k.horizon;

            if (skyMaterial)
            {
                skyMaterial.SetColor("_TopColor", k.top);
                skyMaterial.SetColor("_HorizonColor", k.horizon);
                skyMaterial.SetColor("_BottomColor", MeshBuilder.Shade(k.horizon, 0.85f));
                skyMaterial.SetColor("_SunColor", Color.Lerp(k.light, Color.white, 0.4f));
            }

            bool isNight = night > 0.5f;
            if (isNight != IsNight)
            {
                IsNight = isNight;
                OnNightChanged?.Invoke(isNight);
            }
        }

        private SkyKey Sample(float h)
        {
            if (keys.Count == 1) return keys[0];
            for (int i = 0; i < keys.Count; i++)
            {
                var a = keys[i];
                var b = keys[(i + 1) % keys.Count];
                float bh = b.hour <= a.hour ? b.hour + 24f : b.hour;
                float hh = h < a.hour ? h + 24f : h;
                if (hh >= a.hour && hh <= bh)
                {
                    float t = Mathf.InverseLerp(a.hour, bh, hh);
                    return new SkyKey
                    {
                        hour = h,
                        top = Color.Lerp(a.top, b.top, t),
                        horizon = Color.Lerp(a.horizon, b.horizon, t),
                        light = Color.Lerp(a.light, b.light, t),
                        ambient = Color.Lerp(a.ambient, b.ambient, t),
                        lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t)
                    };
                }
            }
            return keys[0];
        }

        public static string PeriodName(float hour)
        {
            switch (TimeOfDayUtil.FromHour(Mathf.FloorToInt(hour)))
            {
                case TimeOfDayMask.Dawn: return "Bình minh";
                case TimeOfDayMask.Day: return hour < 11 ? "Buổi sáng" : hour < 14 ? "Buổi trưa" : "Buổi chiều";
                case TimeOfDayMask.Dusk: return "Hoàng hôn";
                default: return "Ban đêm";
            }
        }

        public static List<SkyKey> DefaultKeys()
        {
            SkyKey K(float h, string top, string hor, string light, string amb, float inten) => new SkyKey
            {
                hour = h, top = MeshBuilder.Hex(top), horizon = MeshBuilder.Hex(hor),
                light = MeshBuilder.Hex(light), ambient = MeshBuilder.Hex(amb), lightIntensity = inten
            };
            return new List<SkyKey>
            {
                K(0f,    "070C24", "1A2448", "8FA6E6", "29324F", 0.28f),
                K(4.8f,  "0E1434", "3A3358", "9AA0D0", "383A55", 0.18f),
                K(6.2f,  "5878C0", "FFB088", "FFB070", "807480", 0.75f),
                K(8.5f,  "6FA6DC", "D3E6EE", "FFF4DE", "A2AEB8", 1.15f),
                K(13f,   "6AA8E2", "D8EAF1", "FFFCF0", "AEB9C2", 1.25f),
                K(16.5f, "6C9CD6", "EADFC6", "FFE6BC", "A69FA2", 1.1f),
                K(18f,   "5560B0", "FF8C5A", "FF8A4C", "8A6A72", 0.8f),
                K(19.2f, "1E1E52", "8A4E6A", "9A9AD8", "45405E", 0.25f),
                K(21f,   "070C24", "1A2448", "8FA6E6", "29324F", 0.28f),
            };
        }
    }
}
