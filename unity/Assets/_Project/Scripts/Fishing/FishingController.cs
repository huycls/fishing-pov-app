using System;
using FishingPOV.Core;
using FishingPOV.Data;
using FishingPOV.Progression;
using FishingPOV.Save;
using UnityEngine;

namespace FishingPOV.Fishing
{
    public enum FishingState { Idle, Casting, Waiting, Fighting, Result }

    /// <summary>
    /// Bộ não của 1 lượt câu (state machine):
    ///   Idle --vuốt lên--> Casting --phao chạm nước--> Waiting
    ///   Waiting --cá cắn + chạm đúng lúc--> Fighting --kéo vào bờ--> Result (câu được)
    ///   Fighting --đứt dây / sổng--> Result (thất bại)
    ///   Waiting --giữ lâu--> Idle (thu cần)
    ///   Result --chạm--> Idle
    /// </summary>
    public class FishingController : MonoBehaviour
    {
        [Header("Tham chiếu")]
        public FishingInput input;
        public RodRig rodRig;
        public Bobber bobber;
        public FishingLineVisual lineVisual;
        [Tooltip("Vị trí người chơi đứng (thường là Camera)")]
        public Transform playerOrigin;

        [Header("Bãi câu (để trống = dùng bãi người chơi đang chọn)")]
        public FishingSpot spotOverride;

        [Header("Nhịp chơi")]
        public float minCastDistance = 5f;
        public float biteWindow = 0.9f;        // thời gian để giật câu sau khi cá cắn
        public Vector2 nibbleInterval = new Vector2(1.2f, 3f);
        public float holdToReelIn = 0.6f;

        // ===== Sự kiện cho UI / âm thanh =====
        public event Action<FishingState> OnStateChanged;
        public event Action<string> OnMessage;
        public event Action OnBite;
        public event Action<FishFight> OnFightTick;
        public event Action<CatchRecord, FishSpecies, CatchReward> OnCaught;
        public event Action<FightResult> OnFailed;

        public FishingState State { get; private set; } = FishingState.Idle;
        public FishFight CurrentFight { get; private set; }
        public RolledFish? CurrentFish { get; private set; }
        public FishingSpot Spot => spotOverride != null ? spotOverride : GameServices.Db.GetSpot(GameServices.Profile.currentSpotId);

        private readonly System.Random _rng = new System.Random();
        private float _castDistance;
        private float _castPower;
        private float _waitTimer, _nibbleTimer, _biteTimer;
        private bool _biting;
        private float _landedTime, _hookTime;
        private float _holdTime;

        private RodData Rod => GameServices.Db.GetGear<RodData>(GameServices.Profile.equippedRodId);
        private LineData Line => GameServices.Db.GetGear<LineData>(GameServices.Profile.equippedLineId);
        private BaitData Bait => GameServices.Db.GetGear<BaitData>(GameServices.Profile.equippedBaitId);

        private void Start()
        {
            if (playerOrigin == null && Camera.main) playerOrigin = Camera.main.transform;
            bobber.AttachTo(rodRig.rodTip);
            SetState(FishingState.Idle);
            Say("Vuốt lên để quăng cần");
        }

        private void Update()
        {
            if (!GameServices.Ready) return;
            switch (State)
            {
                case FishingState.Idle: UpdateIdle(); break;
                case FishingState.Waiting: UpdateWaiting(); break;
                case FishingState.Fighting: UpdateFighting(); break;
                case FishingState.Result: if (input.Tapped) ResetToIdle(); break;
            }
            lineVisual.tension = State == FishingState.Fighting ? CurrentFight.Tension : (State == FishingState.Waiting ? 0.1f : 0.6f);
            rodRig.tension = State == FishingState.Fighting ? CurrentFight.Tension : 0f;
            rodRig.fishRunning = State == FishingState.Fighting && CurrentFight.IsRunning;
        }

        // ===== Idle -> Casting =====
        private void UpdateIdle()
        {
            if (!input.SwipeUpPower.HasValue) return;
            var spot = Spot;
            if (spot == null) { Say("Chưa chọn bãi câu"); return; }

            float power = input.SwipeUpPower.Value;
            _castPower = power;
            float maxDist = spot.maxCastDistance * (Rod ? Rod.castDistanceMul : 1f);
            _castDistance = Mathf.Lerp(minCastDistance, maxDist, power);

            var fwd = playerOrigin.forward; fwd.y = 0; fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd);
            var dir = (fwd + right * input.SwipeHorizontal * 0.35f).normalized;
            var target = playerOrigin.position + dir * _castDistance;

            SetState(FishingState.Casting);
            rodRig.PlayCast();
            Say("");
            bobber.LaunchTo(rodRig.rodTip.position, target, 0.5f + power * 0.6f, OnBobberLanded);
        }

        private void OnBobberLanded()
        {
            var spot = Spot;
            float mul = Bait ? Bait.biteTimeMul : 1f;
            _waitTimer = UnityEngine.Random.Range(spot.biteWaitRange.x, spot.biteWaitRange.y) * mul;
            _nibbleTimer = UnityEngine.Random.Range(nibbleInterval.x, nibbleInterval.y);
            _biting = false;
            _holdTime = 0f;
            _landedTime = Time.time;
            SetState(FishingState.Waiting);
            Say("Chờ cá cắn... chạm để giật khi phao chìm");
        }

        // ===== Waiting =====
        private void UpdateWaiting()
        {
            // Giữ lâu -> thu cần về
            _holdTime = input.IsHolding ? _holdTime + Time.deltaTime : 0f;
            if (_holdTime >= holdToReelIn) { Say("Thu cần"); ResetToIdle(); return; }

            if (_biting)
            {
                _biteTimer -= Time.deltaTime;
                if (input.Tapped) { Hook(); return; }
                if (_biteTimer <= 0f)
                {
                    _biting = false;
                    _waitTimer = UnityEngine.Random.Range(2f, 6f);
                    Say("Chậm quá, cá nhả mồi rồi!");
                }
                return;
            }

            if (input.Tapped)
            {
                // Giật hụt -> cá xung quanh hoảng, chờ lâu hơn
                _waitTimer += UnityEngine.Random.Range(2f, 4f);
                Say("Giật hụt! Đợi phao chìm hẳn đã");
                return;
            }

            _nibbleTimer -= Time.deltaTime;
            if (_nibbleTimer <= 0f && _waitTimer > 1f)
            {
                bobber.Nibble();
                Haptics.Light();
                _nibbleTimer = UnityEngine.Random.Range(nibbleInterval.x, nibbleInterval.y);
            }

            _waitTimer -= Time.deltaTime;
            if (_waitTimer <= 0f)
            {
                _biting = true;
                _biteTimer = biteWindow;
                bobber.Bite();
                Haptics.Heavy();
                OnBite?.Invoke();
                Say("CÁ CẮN! Chạm ngay!");
            }
        }

        private void Hook()
        {
            var fish = FishRoller.Roll(Spot, Rod, Bait, TimeOfDayUtil.Now(), _rng, _castPower);
            if (!fish.HasValue) { Say("Không có cá nào ở đây lúc này..."); ResetToIdle(); return; }

            CurrentFish = fish;
            _hookTime = Time.time;
            var f = fish.Value;
            CurrentFight = new FishFight(f.species, f.weightG / 1000f, _castDistance, Rod, Line, Spot.maxCastDistance);
            bobber.SetRest(bobber.transform.position);
            Haptics.Heavy();
            SetState(FishingState.Fighting);
            Say("Giữ để thu dây - thả ra khi dây quá căng!");
        }

        // ===== Fighting =====
        private void UpdateFighting()
        {
            var result = CurrentFight.Tick(Time.deltaTime, input.IsHolding);
            bobber.FollowFish(playerOrigin.position, CurrentFight.Distance, CurrentFight.Tension, CurrentFight.IsRunning);
            if (CurrentFight.IsRunning || CurrentFight.Tension > 0.85f) Haptics.Light();
            OnFightTick?.Invoke(CurrentFight);

            switch (result)
            {
                case FightResult.Landed: Land(); break;
                case FightResult.LineBroke:
                    Fail(result, "Đứt dây! Cá đã thoát.");
                    break;
                case FightResult.Escaped:
                    Fail(result, "Cá sổng mất rồi!");
                    break;
            }
        }

        private void Land()
        {
            var f = CurrentFish.Value;
            var p = GameServices.Profile;
            var rec = new CatchRecord
            {
                timestampMs = GameServices.NowMs,
                spotId = Spot.id,
                speciesId = f.species.id,
                weightG = f.weightG,
                lengthMm = f.lengthMm,
                rodId = p.equippedRodId,
                lineId = p.equippedLineId,
                baitId = p.equippedBaitId,
                waitMs = Mathf.RoundToInt((_hookTime - _landedTime) * 1000f),
                fightMs = Mathf.RoundToInt(CurrentFight.ElapsedSeconds * 1000f),
                perfect = CurrentFight.Perfect,
                quality = FishQuality.Compute(f.species, f.weightG, CurrentFight.Perfect)
            };
            CatchLedger.Append(p, rec);
            var reward = GameServices.Progression.ApplyCatch(rec, f.species);
            GameServices.SaveNow();

            SetState(FishingState.Result);
            Say(rec.perfect ? "HOÀN HẢO!" : $"{f.species.displayName} - {rec.WeightKg:0.00} kg");
            if (rec.perfect) Haptics.Heavy();
            OnCaught?.Invoke(rec, f.species, reward);
        }

        private void Fail(FightResult r, string msg)
        {
            SetState(FishingState.Result);
            Say(msg + " (chạm để tiếp tục)");
            OnFailed?.Invoke(r);
        }

        public void ResetToIdle()
        {
            CurrentFight = null;
            CurrentFish = null;
            bobber.ResetFollow();
            bobber.AttachTo(rodRig.rodTip);
            SetState(FishingState.Idle);
            Say("Vuốt lên để quăng cần");
        }

        private void SetState(FishingState s)
        {
            State = s;
            OnStateChanged?.Invoke(s);
        }

        private void Say(string msg) => OnMessage?.Invoke(msg);
    }
}
