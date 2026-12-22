using System.Collections;
using FishingPOV.Environment;
using UnityEngine;

namespace FishingPOV.Fishing
{
    /// <summary>Phao câu: bay theo đường parabol, nhấp nhô trên mặt nước, chìm khi cá cắn.</summary>
    public class Bobber : MonoBehaviour
    {
        public float waterLevel = 0f;
        public float bobAmplitude = 0.03f;
        public float bobSpeed = 2f;
        public float nibbleDepth = 0.06f;
        public float biteDepth = 0.25f;

        public bool InWater { get; private set; }
        public Vector3 RestPosition { get; private set; }

        private Coroutine _anim;
        private float _extraDip;
        private bool _following;
        private Transform _tip;

        public void AttachTo(Transform rodTip)
        {
            StopAnim();
            InWater = false;
            _following = false;
            _tip = rodTip;
            transform.position = rodTip.position + Vector3.down * 0.4f;
        }

        public void LaunchTo(Vector3 from, Vector3 target, float duration, System.Action onLanded)
        {
            StopAnim();
            InWater = false;
            target.y = waterLevel;
            _anim = StartCoroutine(Fly(from, target, duration, onLanded));
        }

        private IEnumerator Fly(Vector3 from, Vector3 to, float duration, System.Action onLanded)
        {
            float height = Mathf.Max(2f, Vector3.Distance(from, to) * 0.35f);
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                var p = Vector3.Lerp(from, to, t);
                p.y += Mathf.Sin(t * Mathf.PI) * height;
                transform.position = p;
                yield return null;
            }
            RestPosition = to;
            transform.position = to;
            InWater = true;
            WaterRipples.Emit(to);
            _extraDip = 0f;
            _following = false;
            _anim = null;
            onLanded?.Invoke();
        }

        public void Nibble() { if (InWater) { Dip(nibbleDepth, 0.18f); WaterRipples.Emit(transform.position); } }
        public void Bite() { if (InWater) { Dip(biteDepth, 0.9f); WaterRipples.Emit(transform.position); } }

        private float _nextRipple;

        private void Dip(float depth, float duration)
        {
            StopAnim();
            _anim = StartCoroutine(DipRoutine(depth, duration));
        }

        private IEnumerator DipRoutine(float depth, float duration)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                _extraDip = Mathf.Sin(t * Mathf.PI) * depth;
                yield return null;
            }
            _extraDip = 0f;
            _anim = null;
        }

        /// <summary>Khi đang kéo cá: phao bám theo vị trí cá (cách người chơi `distance` mét).</summary>
        public void FollowFish(Vector3 origin, float distance, float tension, bool running)
        {
            var dir = RestPosition - origin; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            var side = Vector3.Cross(Vector3.up, dir);
            float wobble = Mathf.Sin(Time.time * (running ? 9f : 3f)) * (running ? 0.6f : 0.2f);
            _following = true;
            var p = origin + dir * distance + side * wobble;
            p.y = WaterSurface.HeightAt(p.x, p.z) - Mathf.Clamp01(tension) * 0.2f;
            if (running && Time.time > _nextRipple) { _nextRipple = Time.time + 0.5f; WaterRipples.Emit(p); }
            transform.position = Vector3.Lerp(transform.position, p, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        public void SetRest(Vector3 p) { RestPosition = p; }

        private void Update()
        {
            if (!InWater)
            {
                // treo lủng lẳng ở đầu cần khi chưa quăng
                if (_anim == null && _tip != null)
                    transform.position = Vector3.Lerp(transform.position, _tip.position + Vector3.down * 0.4f, 1f - Mathf.Exp(-12f * Time.deltaTime));
                return;
            }
            if (_following) return; // đang kéo cá -> FollowFish điều khiển
            var p = RestPosition;
            p.y = WaterSurface.HeightAt(p.x, p.z) + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude - _extraDip;
            transform.position = p;
        }

        public void ResetFollow() { _following = false; }

        private void StopAnim()
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = null;
            _extraDip = 0f;
        }
    }
}
