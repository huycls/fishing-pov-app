using System.Collections.Generic;
using FishingPOV.Core;
using FishingPOV.Environment;
using FishingPOV.Fishing;
using FishingPOV.Online;
using FishingPOV.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>
    /// HUD khi câu:
    ///  - Trên trái: huy hiệu cấp + thanh XP       - Trên phải: xu, số cá, trạng thái đồng bộ
    ///  - Giữa trên: tên bãi + giờ trong ngày       - Giữa: cảnh báo "!" khi cá cắn
    ///  - Dưới: gợi ý thao tác, bảng kéo cá (lực căng có vùng màu + khoảng cách), nút Cửa hàng / Xếp hạng
    /// Mọi tham chiếu được SceneBuilder gán sẵn.
    /// </summary>
    public class FishingHUD : MonoBehaviour
    {
        public FishingController controller;
        public UITheme theme;

        [Header("Cấp & tiền")]
        public TMP_Text levelText;
        public UIBar xpBar;
        public TMP_Text xpText;
        public TMP_Text coinsText;
        public TMP_Text catchesText;
        public Image syncDot;
        public TMP_Text syncText;

        [Header("Bối cảnh")]
        public TMP_Text spotText;
        public TMP_Text clockText;

        [Header("Gợi ý & thông báo")]
        public CanvasGroup hintGroup;
        public TMP_Text hintText;
        public CanvasGroup toastGroup;
        public TMP_Text toastText;
        public RectTransform biteAlert;

        [Header("Kéo cá")]
        public CanvasGroup fightGroup;
        public RectTransform tensionNeedle;
        public RectTransform tensionTrack;
        public TMP_Text tensionLabel;
        public UIBar distanceBar;
        public RectTransform fishMarker;
        public TMP_Text runningText;
        public CanvasGroup perfectChip;    // "HOÀN HẢO" - tắt khi lỡ vào vùng đỏ / chùng dây lâu

        private readonly Queue<string> _toasts = new Queue<string>();
        private float _toastUntil;
        private float? _toastY; // vị trí gốc của thông báo (lấy từ scene)
        private float _nextStats;
        private float _biteHideAt;
        private bool _perfectShown;

        private void OnEnable()
        {
            controller.OnMessage += SetHint;
            controller.OnStateChanged += OnState;
            controller.OnFightTick += OnFight;
            controller.OnBite += OnBite;
            if (GameServices.Ready)
            {
                GameServices.Progression.OnLevelUp += OnLevelUp;
                GameServices.Progression.OnSpotUnlocked += OnSpot;
                GameServices.Progression.OnGearAvailable += OnGear;
                GameServices.Sync.OnSynced += OnSynced;
            }
        }

        private void OnDisable()
        {
            controller.OnMessage -= SetHint;
            controller.OnStateChanged -= OnState;
            controller.OnFightTick -= OnFight;
            controller.OnBite -= OnBite;
            if (GameServices.Ready)
            {
                GameServices.Progression.OnLevelUp -= OnLevelUp;
                GameServices.Progression.OnSpotUnlocked -= OnSpot;
                GameServices.Progression.OnGearAvailable -= OnGear;
                GameServices.Sync.OnSynced -= OnSynced;
            }
        }

        private void Start()
        {
            if (fightGroup) { fightGroup.alpha = 0f; fightGroup.gameObject.SetActive(false); }
            if (toastGroup) { toastGroup.alpha = 0f; toastGroup.gameObject.SetActive(false); }
            if (biteAlert) biteAlert.gameObject.SetActive(false);
            OnState(controller.State);
        }

        // ===== Sự kiện =====
        private void SetHint(string msg)
        {
            if (!hintText) return;
            if (string.IsNullOrEmpty(msg)) { UIAnim.Fade(this, hintGroup, 0f, 0.2f); return; }
            hintText.text = msg;
            UIAnim.Fade(this, hintGroup, 1f, 0.2f);
            UIAnim.Pop(this, hintGroup.transform, 0.25f, 0.9f);
        }

        private void OnState(FishingState s)
        {
            bool fighting = s == FishingState.Fighting;
            if (fightGroup) UIAnim.Fade(this, fightGroup, fighting ? 1f : 0f, 0.2f, true);
            if (fighting && fightGroup) UIAnim.Pop(this, fightGroup.transform, 0.3f, 0.85f);
            if (hintGroup && s == FishingState.Result) UIAnim.Fade(this, hintGroup, 0f, 0.15f);
            if (s != FishingState.Waiting && biteAlert) biteAlert.gameObject.SetActive(false);
            if (perfectChip && fighting)
            {
                _perfectShown = true;
                perfectChip.gameObject.SetActive(true);
                perfectChip.alpha = 1f;
            }
        }

        private void OnBite()
        {
            if (!biteAlert) return;
            biteAlert.gameObject.SetActive(true);
            UIAnim.Pop(this, biteAlert, 0.25f, 0.3f);
            UIAnim.Shake(this, biteAlert, 0.8f, 10f);
            _biteHideAt = Time.time + controller.biteWindow;
        }

        private void OnFight(FishFight f)
        {
            float t = Mathf.Clamp01(f.Tension);
            if (tensionNeedle && tensionTrack)
            {
                float w = tensionTrack.rect.width;
                tensionNeedle.anchoredPosition = new Vector2(Mathf.Lerp(0f, w, t), tensionNeedle.anchoredPosition.y);
                bool danger = f.Tension > 0.85f;
                var img = UIFactory.FillOf(tensionNeedle.GetComponent<Image>()); // ruột kim (viền giữ màu tối)
                if (img) img.color = danger && Mathf.Repeat(Time.time * 8f, 1f) > 0.5f ? theme.danger : Color.white;
            }
            if (tensionLabel)
            {
                var col = t < 0.6f ? theme.success : t < 0.85f ? theme.warning : theme.danger;
                string word = t < 0.6f ? "An toàn" : t < 0.85f ? "Căng" : "SẮP ĐỨT!";
                tensionLabel.text = $"LỰC CĂNG  <color={UITheme.Hex(col)}>{word}</color>";
            }
            if (distanceBar) distanceBar.Set(f.Progress);
            if (fishMarker && distanceBar)
            {
                var track = (RectTransform)distanceBar.transform;
                fishMarker.anchoredPosition = new Vector2(Mathf.Lerp(0f, track.rect.width, f.Progress), fishMarker.anchoredPosition.y);
            }
            if (runningText)
            {
                // Cá vùng -> cảnh báo đỏ; cá Nổi lặn thả lỏng -> nhắc thu dây
                bool show = f.IsRunning || f.InLull;
                runningText.gameObject.SetActive(show);
                if (show)
                {
                    runningText.text = f.IsRunning ? "CÁ ĐANG VÙNG!" : "CÁ THẢ LỎNG - THU DÂY!";
                    runningText.color = f.IsRunning ? theme.danger : theme.teal;
                    runningText.alpha = 0.6f + 0.4f * Mathf.Sin(Time.time * 14f);
                }
            }
            if (perfectChip && _perfectShown && !f.Perfect)
            {
                _perfectShown = false;
                UIAnim.Shake(this, (RectTransform)perfectChip.transform, 0.35f, 8f);
                UIAnim.Fade(this, perfectChip, 0f, 0.4f, true);
            }
        }

        private void OnLevelUp(int lv) => Toast($"<color={UITheme.Hex(theme.accent)}>Lên cấp {lv}!</color>");
        private void OnSpot(Data.FishingSpot s) => Toast($"Mở khóa bãi câu mới: <b>{s.displayName}</b>");
        private void OnGear(Data.GearItem g) => Toast($"Có thể mua: <b>{g.displayName}</b>");
        private void OnSynced(int ok, int rejected) => Toast(rejected > 0 ? $"Đã đồng bộ {ok} cá ({rejected} bị từ chối)" : $"Đã đồng bộ {ok} cá lên bảng xếp hạng");

        public void Toast(string msg) => _toasts.Enqueue(msg);

        // ===== Cập nhật định kỳ =====
        private void Update()
        {
            if (biteAlert && biteAlert.gameObject.activeSelf && Time.time > _biteHideAt) biteAlert.gameObject.SetActive(false);

            if (toastGroup)
            {
                if (Time.unscaledTime > _toastUntil)
                {
                    if (_toasts.Count > 0)
                    {
                        toastText.text = _toasts.Dequeue();
                        _toastUntil = Time.unscaledTime + 2.6f;
                        UIAnim.Fade(this, toastGroup, 1f, 0.2f);
                        var rt = (RectTransform)toastGroup.transform;
                        if (_toastY == null) _toastY = rt.anchoredPosition.y;
                        var home = new Vector2(rt.anchoredPosition.x, _toastY.Value);
                        UIAnim.Slide(this, rt, home + new Vector2(0, 80f), home, 0.35f);
                    }
                    else if (toastGroup.gameObject.activeSelf && toastGroup.alpha > 0.99f)
                        UIAnim.Fade(this, toastGroup, 0f, 0.25f, true);
                }
            }

            if (Time.unscaledTime < _nextStats || !GameServices.Ready) return;
            _nextStats = Time.unscaledTime + 0.25f;
            var p = GameServices.Profile;

            if (levelText) levelText.text = p.level.ToString();
            int need = ProgressionService.XpForLevel(p.level);
            if (xpBar) xpBar.Set(p.xp / (float)need);
            if (xpText) xpText.text = $"{p.xp:N0}/{need:N0} XP";
            if (coinsText) coinsText.text = $"{p.coins:N0}";
            if (catchesText) catchesText.text = $"{p.totalCatches:N0} cá";

            if (syncText)
            {
                var cfg = GameServices.Backend;
                int pending = GameServices.Sync.PendingCount;
                Color dot; string label;
                if (cfg == null || !cfg.IsConfigured) { dot = theme.textDim; label = "Offline"; }
                else if (!NetworkMonitor.IsOnline) { dot = theme.danger; label = "Mất mạng"; }
                else if (GameServices.Sync.IsSyncing) { dot = theme.warning; label = "Đang đồng bộ"; }
                else { dot = theme.success; label = "Online"; }
                if (pending > 0) label += $" • {pending} chờ";
                syncText.text = label;
                if (syncDot) syncDot.color = dot;
            }

            var spot = controller.Spot;
            if (spotText && spot) spotText.text = spot.displayName;
            if (clockText)
            {
                float h = TimeOfDayUtil.CurrentHour();
                int hh = Mathf.FloorToInt(h) % 24, mm = Mathf.FloorToInt((h - Mathf.Floor(h)) * 60f);
                clockText.text = $"{hh:00}:{mm:00}  •  {DayNightCycle.PeriodName(h)}";
            }
        }
    }
}
