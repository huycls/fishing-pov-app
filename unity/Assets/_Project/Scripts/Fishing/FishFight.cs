using FishingPOV.Data;
using UnityEngine;

namespace FishingPOV.Fishing
{
    public enum FightResult { Ongoing, Landed, LineBroke, Escaped }

    /// <summary>Thông số chuyển động theo từng kiểu hành vi cá (cân bằng bằng mô phỏng, xem README).</summary>
    public struct BehaviorProfile
    {
        public float runChanceMul;   // tần suất vùng
        public Vector2 runDuration;  // độ dài mỗi lần vùng (giây)
        public float runForce;       // lực nhân lên khi vùng
        public float noiseMul;       // độ rung lắc ngẫu nhiên
        public float baseMul;        // lực nền
        public float lullEvery;      // Nổi lặn: chu kỳ thả lỏng (0 = không có)
        public float lullDuration;
        public float runDragMul;     // Lao sâu: kéo dây ra nhanh hơn khi vùng

        public static BehaviorProfile For(FishBehavior b)
        {
            switch (b)
            {
                case FishBehavior.Smooth:  return new BehaviorProfile { runChanceMul = 0.4f, runDuration = new Vector2(1.2f, 2.4f), runForce = 1.35f, noiseMul = 0.4f, baseMul = 1f, runDragMul = 1f };
                case FishBehavior.Sinker:  return new BehaviorProfile { runChanceMul = 0.6f, runDuration = new Vector2(1.5f, 3f), runForce = 1.5f, noiseMul = 0.6f, baseMul = 1.15f, runDragMul = 1.4f };
                case FishBehavior.Floater: return new BehaviorProfile { runChanceMul = 0.8f, runDuration = new Vector2(0.6f, 1.4f), runForce = 1.6f, noiseMul = 0.8f, baseMul = 0.95f, lullEvery = 3.5f, lullDuration = 1.3f, runDragMul = 1f };
                case FishBehavior.Dart:    return new BehaviorProfile { runChanceMul = 2.2f, runDuration = new Vector2(0.3f, 0.7f), runForce = 2.1f, noiseMul = 1.3f, baseMul = 0.9f, runDragMul = 1f };
                default:                   return new BehaviorProfile { runChanceMul = 1f, runDuration = new Vector2(0.7f, 2f), runForce = 1.7f, noiseMul = 1f, baseMul = 1f, runDragMul = 1f };
            }
        }
    }

    /// <summary>
    /// Mô phỏng cuộc giằng co với cá (thuần logic, không phụ thuộc MonoBehaviour -> dễ viết unit test).
    ///
    /// Người chơi GIỮ để quay máy (thu dây), THẢ để nhả dây.
    /// - Giữ khi cá đang vùng mạnh -> lực căng tăng vọt -> đứt dây.
    /// - Thả quá lâu -> dây chùng -> cá sổng.
    /// - Cá mệt dần (energy giảm), mệt nhanh hơn khi dây căng.
    /// </summary>
    public class FishFight
    {
        // ===== Thông số tinh chỉnh cảm giác =====
        public static float ReelSpeed = 2.2f;          // m/s thu dây khi cá không kháng cự
        public static float BreakHoldTime = 0.35f;     // căng >= 100% bao lâu thì đứt
        public static float SlackEscapeTime = 2.5f;    // dây chùng bao lâu thì sổng
        public static float SlackThreshold = 0.08f;
        public static float TensionSmoothing = 6f;
        /// <summary>Lực căng vượt ngưỡng này (vùng đỏ) là mất "Hoàn hảo".</summary>
        public static float DangerZone = 0.85f;
        /// <summary>Dây chùng liên tục quá lâu cũng mất "Hoàn hảo".</summary>
        public static float PerfectSlackLimit = 1f;

        public float Distance { get; private set; }
        public float StartDistance { get; }
        public float Tension { get; private set; }     // 0..1+ (>=1 là nguy hiểm)
        public float Energy { get; private set; } = 1f; // 0..1
        public bool IsRunning => _runTimer > 0f;
        public float ElapsedSeconds { get; private set; }
        public float Progress => 1f - Mathf.Clamp01(Distance / StartDistance);
        /// <summary>Chưa lần nào vào vùng đỏ / chùng dây lâu -> câu hoàn hảo.</summary>
        public bool Perfect { get; private set; } = true;
        /// <summary>Đang trong nhịp thả lỏng (cá Nổi lặn).</summary>
        public bool InLull { get; private set; }
        public FishBehavior Behavior => _sp.behavior;

        private readonly FishSpecies _sp;
        private readonly RodData _rod;
        private readonly LineData _line;
        private readonly float _baseForce;
        private readonly float _maxDistance;
        private float _runTimer;
        private float _overTime;
        private float _slackTime;
        private float _noiseSeed;
        private readonly BehaviorProfile _bp;
        private readonly float _lullPhase;

        public FishFight(FishSpecies sp, float weightKg, float startDistance, RodData rod, LineData line, float maxDistance)
        {
            _sp = sp;
            _rod = rod;
            _line = line;
            StartDistance = Distance = Mathf.Max(2f, startDistance);
            _maxDistance = Mathf.Max(maxDistance, startDistance) * 1.25f;
            float sizeT = Mathf.InverseLerp(sp.minWeightKg, sp.maxWeightKg, weightKg);
            _bp = BehaviorProfile.For(sp.behavior);
            _baseForce = sp.strength * (0.45f + 0.75f * sizeT) * _bp.baseMul;
            _noiseSeed = Random.value * 100f;
            _lullPhase = Random.value * 3f;
            Tension = 0.3f;
        }

        public FightResult Tick(float dt, bool reeling)
        {
            ElapsedSeconds += dt;

            // Cá thỉnh thoảng "chạy" (vùng mạnh), xác suất phụ thuộc độ giật và sức còn lại
            if (_runTimer > 0f) _runTimer -= dt;
            else if (Random.value < _sp.erratic * 0.35f * _bp.runChanceMul * Energy * dt)
                _runTimer = Random.Range(_bp.runDuration.x, _bp.runDuration.y);

            float noise = (Mathf.PerlinNoise(_noiseSeed, ElapsedSeconds * 1.7f) - 0.5f) * _sp.erratic * _bp.noiseMul;
            float pull = _baseForce * (0.35f + 0.65f * Energy) * (IsRunning ? _bp.runForce : 1f) + noise;
            InLull = _bp.lullEvery > 0f && Mathf.Repeat(ElapsedSeconds + _lullPhase, _bp.lullEvery) < _bp.lullDuration;
            if (InLull) pull *= 0.15f;
            pull = Mathf.Max(0.05f, pull);

            float reelPower = _rod != null ? _rod.reelPower : 1f;
            float absorb = _rod != null ? _rod.flexAbsorb : 0.2f;
            float breakStr = _line != null ? _line.breakStrength : 1f;

            float rawTension;
            if (reeling)
            {
                rawTension = 0.3f + pull * 0.9f;
                float gain = ReelSpeed * reelPower * Mathf.Clamp01(1.15f - pull * 0.55f);
                Distance -= gain * dt;
            }
            else
            {
                rawTension = pull * 0.3f;
                Distance += pull * (IsRunning ? 1.8f * _bp.runDragMul : 0.5f) * dt; // cá kéo dây ra
            }

            float target = rawTension * (1f - absorb) / breakStr;
            Tension = Mathf.Lerp(Tension, target, 1f - Mathf.Exp(-TensionSmoothing * dt));

            // Cá mệt dần, nhanh hơn khi dây căng
            Energy = Mathf.Max(0f, Energy - dt * (0.035f + Tension * 0.07f) / Mathf.Max(0.1f, _sp.stamina));

            if (Tension >= DangerZone) Perfect = false;

            // Kết quả
            _overTime = Tension >= 1f ? _overTime + dt : 0f;
            if (_overTime >= BreakHoldTime) return FightResult.LineBroke;

            _slackTime = Tension <= SlackThreshold ? _slackTime + dt : 0f;
            if (_slackTime >= PerfectSlackLimit) Perfect = false;
            if (_slackTime >= SlackEscapeTime) return FightResult.Escaped;
            if (Distance >= _maxDistance) return FightResult.Escaped;

            if (Distance <= 1f) return FightResult.Landed;
            return FightResult.Ongoing;
        }
    }
}
