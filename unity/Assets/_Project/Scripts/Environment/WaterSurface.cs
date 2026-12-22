using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Nguồn sự thật duy nhất cho sóng nước: đặt tham số toàn cục cho shader và cho C#
    /// cùng 1 công thức để phao, lá sen, thuyền nổi đúng trên mặt sóng.
    /// </summary>
    [ExecuteAlways]
    public class WaterSurface : MonoBehaviour
    {
        public float amplitude = 0.14f;
        public float wavelength = 7f;
        public float speed = 1.2f;
        public float waterLevel = 0f;

        public static float Amplitude = 0.14f, Wavelength = 7f, Speed = 1.2f, Level;
        /// <summary>Đồng hồ dùng chung cho sóng và vòng gợn (giây).</summary>
        public static float Clock { get; private set; }

        private static readonly int WaveId = Shader.PropertyToID("_FP_Wave");

        private void Update()
        {
            Amplitude = amplitude; Wavelength = wavelength; Speed = speed; Level = waterLevel;
            Clock = Application.isPlaying ? Time.timeSinceLevelLoad : Time.realtimeSinceStartup;
            Shader.SetGlobalVector(WaveId, new Vector4(amplitude, wavelength, speed, Clock));
        }

        /// <summary>PHẢI giống WaveHeight() trong LowPolyWater.shader.</summary>
        public static float HeightAt(float x, float z)
        {
            float k = 6.2831853f / Mathf.Max(0.1f, Wavelength);
            float t = Clock, s = Speed;
            float h = Mathf.Sin(x * k + t * s)
                      + Mathf.Sin(z * k * 0.8f + t * s * 1.3f)
                      + Mathf.Sin((x + z) * k * 0.6f + t * s * 0.7f);
            return Level + h * (Amplitude / 3f);
        }

        /// <summary>Pháp tuyến gần đúng (để vật nổi nghiêng theo sóng).</summary>
        public static Vector3 NormalAt(float x, float z)
        {
            const float e = 0.3f;
            float hx = HeightAt(x + e, z) - HeightAt(x - e, z);
            float hz = HeightAt(x, z + e) - HeightAt(x, z - e);
            return new Vector3(-hx, 2f * e, -hz).normalized;
        }
    }

    /// <summary>Phát vòng gợn sóng trên mặt nước (tối đa 4 vòng cùng lúc).</summary>
    public static class WaterRipples
    {
        private static readonly Vector4[] Ripples = new Vector4[4];
        private static int _next;
        private static readonly int RipplesId = Shader.PropertyToID("_FP_Ripples");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            for (int i = 0; i < Ripples.Length; i++) Ripples[i] = new Vector4(0, 0, 0, -1000f);
            Shader.SetGlobalVectorArray(RipplesId, Ripples);
        }

        public static void Emit(Vector3 pos)
        {
            Ripples[_next] = new Vector4(pos.x, pos.y, pos.z, WaterSurface.Clock);
            _next = (_next + 1) % Ripples.Length;
            Shader.SetGlobalVectorArray(RipplesId, Ripples);
        }
    }
}
