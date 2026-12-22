using UnityEngine;

namespace FishingPOV.Fishing
{
    /// <summary>
    /// Rung máy. Handheld.Vibrate của Unity chỉ có 1 kiểu rung dài.
    /// TODO: thay bằng plugin rung chi tiết (vd. "Nice Vibrations" / Core Haptics iOS, VibrationEffect Android)
    /// để có rung nhẹ khi cá rỉa mồi và rung mạnh khi cá cắn.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        private static float _last;

        public static void Light() => Pulse(0.25f);
        public static void Heavy() => Pulse(0.1f);

        private static void Pulse(float minInterval)
        {
            if (!Enabled || Time.unscaledTime - _last < minInterval) return;
            _last = Time.unscaledTime;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
