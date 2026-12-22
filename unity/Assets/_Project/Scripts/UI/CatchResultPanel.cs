using FishingPOV.Core;
using FishingPOV.Data;
using FishingPOV.Fishing;
using FishingPOV.Progression;
using FishingPOV.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>
    /// Thẻ khoe cá: dải màu theo độ hiếm, sao, cân nặng chạy số, huy hiệu (loài mới / kỷ lục / lên cấp), phần thưởng.
    /// TODO: hiển thị model 3D con cá xoay trong thẻ + nút chụp ảnh chia sẻ.
    /// </summary>
    public class CatchResultPanel : MonoBehaviour
    {
        public FishingController controller;
        public UITheme theme;

        public CanvasGroup root;          // nền tối toàn màn hình
        public RectTransform card;
        public Image banner;
        public TMP_Text rarityText;
        public TMP_Text nameText;
        public TMP_Text starsText;
        public TMP_Text weightText;
        public TMP_Text lengthText;
        public TMP_Text badgesText;
        public TMP_Text qualityText;      // "● Vàng  •  Kiểu: Giật cục"
        public TMP_Text xpText;
        public TMP_Text coinsText;
        public Button continueButton;

        private void Awake()
        {
            if (root) { root.alpha = 0f; root.gameObject.SetActive(false); }
            if (continueButton) continueButton.onClick.AddListener(Continue);
        }

        private void OnEnable() { controller.OnCaught += Show; controller.OnStateChanged += OnState; }
        private void OnDisable() { controller.OnCaught -= Show; controller.OnStateChanged -= OnState; }

        private void OnState(FishingState s)
        {
            if (s == FishingState.Idle && root && root.gameObject.activeSelf) UIAnim.Fade(this, root, 0f, 0.15f, true);
        }

        private void Show(CatchRecord r, FishSpecies sp, CatchReward reward)
        {
            if (!root) return;
            int rar = (int)sp.rarity;
            var col = theme.Rarity(rar);

            banner.color = col;
            rarityText.text = UITheme.RarityName(rar).ToUpperInvariant();
            nameText.text = sp.displayName;
            starsText.text = $"<color={UITheme.Hex(col)}>{new string('●', rar + 1)}</color><color=#4B2F1C40>{new string('●', 4 - rar)}</color>";
            lengthText.text = $"Dài {r.LengthCm:0.0} cm";

            var badges = "";
            string Chip(string text, Color c) => $"<color={UITheme.Hex(c)}>{text}</color>   ";
            if (reward.perfect) badges += Chip("HOÀN HẢO", theme.teal);
            if (reward.isNewSpecies) badges += Chip("LOÀI MỚI", theme.success);
            if (reward.isPersonalBest) badges += Chip("KỶ LỤC CÁ NHÂN", theme.accent);
            if (reward.levelsGained > 0) badges += Chip($"LÊN CẤP {GameServices.Profile.level}", theme.teal);
            badgesText.text = badges.TrimEnd();

            if (qualityText)
            {
                var qc = FishQuality.ColorOf(reward.quality);
                qualityText.text = $"<color={UITheme.Hex(qc)}>● {FishQuality.Name(reward.quality)}</color>" +
                                   $"   •   Kiểu: {FishBehaviorInfo.Name(sp.behavior)}";
            }
            xpText.text = $"+{reward.xp} XP";
            coinsText.text = $"+{reward.coins} xu";

            root.gameObject.SetActive(true);
            UIAnim.Fade(this, root, 1f, 0.2f);
            UIAnim.Pop(this, card, 0.45f, 0.5f);
            UIAnim.CountUp(this, weightText, r.WeightKg, "{0:0.00} kg", 0.9f);
        }

        public void Continue()
        {
            UIAnim.Fade(this, root, 0f, 0.15f, true);
            controller.ResetToIdle();
        }
    }
}
