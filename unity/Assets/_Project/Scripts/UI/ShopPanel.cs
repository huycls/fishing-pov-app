using System;
using System.Collections.Generic;
using FishingPOV.Core;
using FishingPOV.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>
    /// Cửa hàng 4 tab (Bãi câu / Cần / Dây / Mồi). Mỗi món là 1 thẻ: bậc, tên, chỉ số, nút hành động.
    /// Thẻ được sinh lúc chạy từ GameDatabase -> thêm món mới chỉ cần thêm asset.
    /// TODO: mỗi bãi câu là 1 scene riêng (FishingSpot.sceneName) - hiện đổi bãi trong cùng scene.
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        public enum Tab { Spots, Rods, Lines, Baits }

        public UITheme theme;
        public CanvasGroup root;
        public RectTransform window;
        public RectTransform listContent;
        public ScrollRect scroll;
        public TMP_Text coinsText;
        public TMP_Text messageText;
        public Button[] tabButtons = new Button[4];

        private Tab _tab = Tab.Rods;
        private float _msgUntil;

        private void Awake()
        {
            UIFactory.UseTheme(theme);
            if (root) { root.alpha = 0f; root.gameObject.SetActive(false); }
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int idx = i;
                if (tabButtons[i]) tabButtons[i].onClick.AddListener(() => SelectTab((Tab)idx));
            }
        }

        public void Open()
        {
            root.gameObject.SetActive(true);
            UIAnim.Fade(this, root, 1f, 0.2f);
            UIAnim.Pop(this, window, 0.35f, 0.85f);
            Rebuild();
        }

        public void Close() => UIAnim.Fade(this, root, 0f, 0.15f, true);

        public void SelectTab(Tab t)
        {
            _tab = t;
            Rebuild();
            if (scroll) scroll.verticalNormalizedPosition = 1f;
        }

        private void Update()
        {
            if (messageText && messageText.gameObject.activeSelf && Time.unscaledTime > _msgUntil) messageText.gameObject.SetActive(false);
        }

        private void Rebuild()
        {
            if (!GameServices.Ready) return;
            var db = GameServices.Db;
            var p = GameServices.Profile;
            coinsText.text = $"{p.coins:N0} xu   <color={UITheme.Hex(theme.textDarkDim)}>•  Cấp {p.level}  •  {p.totalCatches} cá</color>";

            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (!tabButtons[i]) continue;
                bool on = i == (int)_tab;
                UIFactory.SetButtonColor(tabButtons[i], on ? theme.accent : theme.tabOff, on ? theme.text : theme.textDark);
            }

            UIFactory.Clear(listContent);
            switch (_tab)
            {
                case Tab.Spots: foreach (var s in db.spots) if (s) SpotCard(s); break;
                case Tab.Rods: foreach (var g in db.rods) if (g) GearCard(g, p.equippedRodId, $"Tầm quăng x{g.castDistanceMul:0.##}  •  Lực kéo x{g.reelPower:0.##}  •  May mắn +{g.sizeLuck * 100:0}%"); break;
                case Tab.Lines: foreach (var g in db.lines) if (g) GearCard(g, p.equippedLineId, $"Chịu lực x{g.breakStrength:0.##}"); break;
                case Tab.Baits: foreach (var g in db.baits) if (g) GearCard(g, p.equippedBaitId, $"Cá cắn nhanh x{1f / Mathf.Max(0.01f, g.biteTimeMul):0.##}  •  Cá hiếm +{g.rarityBonus * 100:0}%"); break;
            }
        }

        private void SpotCard(FishingSpot s)
        {
            var p = GameServices.Profile;
            var prog = GameServices.Progression;
            int species = 0; foreach (var f in s.fish) if (f?.species) species++;
            string stats = $"{species} loài cá  •  Quăng tối đa {s.maxCastDistance:0} m";

            if (p.currentSpotId == s.id) Card(1, s.displayName, stats, "Đang ở đây", ButtonStyle.Active, null);
            else if (p.HasSpot(s.id)) Card(1, s.displayName, stats, "Đi tới", ButtonStyle.Secondary, () => { p.currentSpotId = s.id; Msg($"Đã chuyển tới {s.displayName}"); });
            else if (prog.IsSpotAvailable(s)) Card(1, s.displayName, stats, $"Mở {s.unlockPrice:N0} xu", ButtonStyle.Buy,
                () => Msg(prog.TryBuySpot(s, out var e) ? $"Đã mở khóa {s.displayName}!" : e));
            else Card(1, s.displayName, stats, $"Cấp {s.unlockLevel} • {s.unlockTotalCatches} cá", ButtonStyle.Locked, null);
        }

        private void GearCard(GearItem g, string equippedId, string stats)
        {
            var p = GameServices.Profile;
            var prog = GameServices.Progression;
            if (equippedId == g.id) Card(g.tier, g.displayName, stats, "Đang dùng", ButtonStyle.Active, null);
            else if (p.Owns(g.id)) Card(g.tier, g.displayName, stats, "Trang bị", ButtonStyle.Secondary, () => { prog.Equip(g); Msg($"Đã trang bị {g.displayName}"); });
            else if (prog.IsGearAvailable(g)) Card(g.tier, g.displayName, stats, $"{g.price:N0} xu", ButtonStyle.Buy, () =>
            {
                if (prog.TryBuyGear(g, out var e)) { prog.Equip(g); Msg($"Đã mua {g.displayName}!"); }
                else Msg(e);
            });
            else Card(g.tier, g.displayName, stats, $"Cấp {g.unlockLevel} • {g.unlockTotalCatches} cá", ButtonStyle.Locked, null);
        }

        private enum ButtonStyle { Buy, Secondary, Active, Locked }

        private void Card(int tier, string title, string stats, string action, ButtonStyle style, Action onClick)
        {
            bool locked = style == ButtonStyle.Locked;
            // Thẻ màu da bò, viền nâu - giống các dòng "Reward / Progress" trong ảnh mẫu
            var card = UIFactory.Framed(listContent, "Card", theme, locked ? MeshTint(theme.panelLight, 0.85f) : theme.panelLight, theme.cardBorder, 4f, 1.1f);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 160;

            // Huy hiệu bậc: đĩa tròn viền tối, màu theo bậc
            var tierCol = locked ? theme.neutral : theme.Rarity(Mathf.Clamp(tier - 1, 0, 4));
            var badge = UIFactory.Disc(card.transform, "Tier", theme, tierCol, 5f);
            badge.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(104, 104));
            UIFactory.Label(badge.transform, "T", tier.ToString(), 48, theme.text, TextAlignmentOptions.Center, FontStyles.Bold, true)
                .rectTransform.Stretch(0, 0, 0, 5);

            var name = UIFactory.Label(card.transform, "Name", title, 36, locked ? theme.textDarkDim : theme.textDark, TextAlignmentOptions.Left, FontStyles.Bold);
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(142, -22), new Vector2(470, 50));
            var st = UIFactory.Label(card.transform, "Stats", stats, 24, theme.textDarkDim, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            st.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(142, -78), new Vector2(480, 64));

            if (style == ButtonStyle.Active)
            {
                // Đang dùng / đang ở: nhãn xanh lá kiểu chữ "Completed" trong ảnh mẫu
                UIFactory.Label(card.transform, "Status", action, 32, theme.success, TextAlignmentOptions.Center, FontStyles.Bold, true)
                    .rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(250, 90));
                return;
            }

            Color face = style == ButtonStyle.Buy ? theme.accent : style == ButtonStyle.Secondary ? theme.teal : theme.neutral;
            var btn = UIFactory.MakeButton(card.transform, "Action", action, theme, face, theme.text, style == ButtonStyle.Locked ? 22f : 28f);
            ((RectTransform)btn.transform).Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(250, 100));
            btn.interactable = onClick != null;
            if (onClick != null)
                btn.onClick.AddListener(() => { onClick(); GameServices.SaveNow(); Rebuild(); });
        }

        private static Color MeshTint(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        private void Msg(string m)
        {
            if (!messageText) return;
            messageText.text = m;
            messageText.gameObject.SetActive(true);
            UIAnim.Pop(this, messageText.transform, 0.25f, 0.8f);
            _msgUntil = Time.unscaledTime + 2.2f;
        }
    }
}
