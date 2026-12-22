using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FishingPOV.UI
{
    /// <summary>Tween tối giản cho UI (không cần DOTween). Mỗi đối tượng chỉ chạy 1 tween cùng loại tại 1 thời điểm.</summary>
    public static class UIAnim
    {
        private static readonly Dictionary<(Object, string), Coroutine> Running = new Dictionary<(Object, string), Coroutine>();

        private static void Start(MonoBehaviour host, Object target, string kind, IEnumerator routine)
        {
            if (host == null || !host.isActiveAndEnabled) return;
            var key = (target, kind);
            if (Running.TryGetValue(key, out var c) && c != null) host.StopCoroutine(c);
            Running[key] = host.StartCoroutine(routine);
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        }

        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3);

        /// <summary>Phóng to bật nảy từ `from` -> 1.</summary>
        public static void Pop(MonoBehaviour host, Transform t, float dur = 0.35f, float from = 0.6f)
            => Start(host, t, "scale", PopRoutine(t, dur, from));

        private static IEnumerator PopRoutine(Transform t, float dur, float from)
        {
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                float s = Mathf.LerpUnclamped(from, 1f, EaseOutBack(e / dur));
                t.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        public static void Fade(MonoBehaviour host, CanvasGroup g, float to, float dur = 0.2f, bool deactivateAtZero = false)
        {
            if (g == null) return;
            if (to > 0f && !g.gameObject.activeSelf) g.gameObject.SetActive(true);
            Start(host, g, "fade", FadeRoutine(g, to, dur, deactivateAtZero));
        }

        private static IEnumerator FadeRoutine(CanvasGroup g, float to, float dur, bool deactivate)
        {
            float from = g.alpha;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, EaseOutCubic(e / dur));
                yield return null;
            }
            g.alpha = to;
            g.interactable = g.blocksRaycasts = to > 0.5f;
            if (deactivate && to <= 0f) g.gameObject.SetActive(false);
        }

        public static void Slide(MonoBehaviour host, RectTransform rt, Vector2 from, Vector2 to, float dur = 0.3f)
            => Start(host, rt, "slide", SlideRoutine(rt, from, to, dur));

        private static IEnumerator SlideRoutine(RectTransform rt, Vector2 from, Vector2 to, float dur)
        {
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOutBack(e / dur));
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        /// <summary>Rung lắc (dùng cho cảnh báo cá cắn).</summary>
        public static void Shake(MonoBehaviour host, RectTransform rt, float dur = 0.5f, float strength = 14f)
            => Start(host, rt, "shake", ShakeRoutine(rt, dur, strength));

        private static IEnumerator ShakeRoutine(RectTransform rt, float dur, float strength)
        {
            var basePos = rt.anchoredPosition;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                float k = 1f - e / dur;
                rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(e * 60f), Mathf.Cos(e * 47f)) * strength * k;
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(e * 40f) * 8f * k);
                yield return null;
            }
            rt.anchoredPosition = basePos;
            rt.localRotation = Quaternion.identity;
        }

        /// <summary>Đếm số tăng dần trên text (vd. cân nặng cá).</summary>
        public static void CountUp(MonoBehaviour host, TMPro.TMP_Text text, float to, string format, float dur = 0.8f)
            => Start(host, text, "count", CountRoutine(text, to, format, dur));

        private static IEnumerator CountRoutine(TMPro.TMP_Text text, float to, string format, float dur)
        {
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                text.text = string.Format(format, to * EaseOutCubic(e / dur));
                yield return null;
            }
            text.text = string.Format(format, to);
        }
    }
}
