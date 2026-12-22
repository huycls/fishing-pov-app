using System.Collections.Generic;
using FishingPOV.Core;
using FishingPOV.Data;
using FishingPOV.Fishing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>
    /// Sổ tay cá (bộ sưu tập):
    ///  - Loài đã câu: tên, số con, kỷ lục cân nặng/chiều dài, chất lượng tốt nhất, số lần hoàn hảo, kiểu vùng vẫy.
    ///  - Loài chưa câu: hiện "???" kèm GỢI Ý điều kiện (bãi câu, giờ, mồi) để người chơi có mục tiêu săn.
    /// Thẻ sinh lúc chạy từ GameDatabase.
    /// </summary>
    public class FishdexPanel : MonoBehaviour
    {
        public UITheme theme;
        public CanvasGroup root;
        public RectTransform window;
        public RectTransform listContent;
        public TMP_Text progressText;
        public UIBar progressBar;

        private void Awake()
        {
            UIFactory.UseTheme(theme);
            if (root) { root.alpha = 0f; root.gameObject.SetActive(false); }
        }

        public void Open()
        {
            root.gameObject.SetActive(true);
            UIAnim.Fade(this, root, 1f, 0.2f);
            UIAnim.Pop(this, window, 0.35f, 0.85f);
            Rebuild();
        }

        public void Close() => UIAnim.Fade(this, root, 0f, 0.15f, true);

        private void Rebuild()
        {
            if (!GameServices.Ready) return;
            var db = GameServices.Db;
            var p = GameServices.Profile;
            UIFactory.Clear(listContent);

            int caught = 0, total = 0;
            // Sắp xếp: theo bãi câu, rồi theo độ hiếm
            var list = new List<FishSpecies>();
            foreach (var sp in db.species) if (sp) list.Add(sp);
            list.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : string.CompareOrdinal(a.id, b.id));

            foreach (var sp in list)
            {
                total++;
                var st = p.GetStats(sp.id, false);
                bool known = st != null && st.count > 0;
                if (known) caught++;
                Card(sp, st, known);
            }

            progressText.text = $"Đã câu <color={UITheme.Hex(theme.accent)}><b>{caught}</b></color> / {total} loài";
            if (progressBar) progressBar.Set(total > 0 ? caught / (float)total : 0f);
        }

        private void Card(FishSpecies sp, Save.SpeciesStats st, bool known)
        {
            var rarCol = theme.Rarity((int)sp.rarity);
            var card = UIFactory.Framed(listContent, "Card", theme, known ? theme.panelLight : MeshTint(theme.panelLight, 0.85f), theme.cardBorder, 4f, 1.1f);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 184;

            // Huy hiệu: màu độ hiếm, chữ cái đầu (hoặc "?")
            var badge = UIFactory.Disc(card.transform, "Badge", theme, known ? rarCol : theme.neutral, 5f);
            badge.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(116, 116));
            string letter = known && sp.displayName.Length > 0 ? sp.displayName.Substring(sp.displayName.LastIndexOf(' ') + 1, 1).ToUpperInvariant() : "?";
            UIFactory.Label(badge.transform, "L", letter, 56, theme.text, TextAlignmentOptions.Center, FontStyles.Bold, true)
                .rectTransform.Stretch(0, 0, 0, 6);

            string title = known
                ? $"{sp.displayName}  <size=70%><color={UITheme.Hex(MeshTint(rarCol, 0.75f))}>{UITheme.RarityName((int)sp.rarity)}</color></size>"
                : $"???  <size=70%>{UITheme.RarityName((int)sp.rarity)}</size>";
            UIFactory.Label(card.transform, "Name", title, 34, known ? theme.textDark : theme.textDarkDim, TextAlignmentOptions.Left, FontStyles.Bold)
                .rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(152, -18), new Vector2(760, 48));

            string line1, line2;
            if (known)
            {
                var qc = MeshTint(FishQuality.ColorOf(st.bestQuality), 0.7f);
                line1 = $"Đã câu {st.count} con   •   Kỷ lục {st.bestWeightG / 1000f:0.00} kg / {st.bestLengthMm / 10f:0.0} cm";
                line2 = $"Tốt nhất <color={UITheme.Hex(qc)}>● {FishQuality.Name(st.bestQuality)}</color>   •   Hoàn hảo {st.perfectCount} lần   •   Kiểu: {FishBehaviorInfo.Name(sp.behavior)}";
            }
            else
            {
                line1 = "Gợi ý: " + SpotHint(sp);
                line2 = $"Giờ: {TimeHint(sp.activeTime)}   •   Mồi: {BaitHint(sp)}";
            }
            UIFactory.Label(card.transform, "Line1", line1, 24, theme.textDarkDim, TextAlignmentOptions.Left, FontStyles.Bold)
                .rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(152, -74), new Vector2(770, 36));
            UIFactory.Label(card.transform, "Line2", line2, 24, theme.textDarkDim, TextAlignmentOptions.Left, FontStyles.Bold)
                .rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(152, -116), new Vector2(770, 36));
        }

        private static string SpotHint(FishSpecies sp)
        {
            var p = GameServices.Profile;
            var names = new List<string>();
            foreach (var s in GameServices.Db.spots)
            {
                if (s == null) continue;
                foreach (var e in s.fish)
                    if (e != null && e.species == sp && e.weight > 0)
                    {
                        names.Add(p.HasSpot(s.id) ? s.displayName : s.displayName + " (chưa mở)");
                        break;
                    }
            }
            return names.Count > 0 ? string.Join(", ", names) : "chưa rõ";
        }

        private static string TimeHint(TimeOfDayMask m)
        {
            if (m == TimeOfDayMask.All) return "cả ngày";
            var parts = new List<string>();
            if ((m & TimeOfDayMask.Dawn) != 0) parts.Add("bình minh");
            if ((m & TimeOfDayMask.Day) != 0) parts.Add("ban ngày");
            if ((m & TimeOfDayMask.Dusk) != 0) parts.Add("hoàng hôn");
            if ((m & TimeOfDayMask.Night) != 0) parts.Add("ban đêm");
            return string.Join(", ", parts);
        }

        private static string BaitHint(FishSpecies sp)
        {
            if (sp.preferredBaitIds == null || sp.preferredBaitIds.Length == 0) return "loại nào cũng được";
            var names = new List<string>();
            foreach (var id in sp.preferredBaitIds)
            {
                var g = GameServices.Db.GetGear(id);
                names.Add(g ? g.displayName : id);
            }
            return string.Join(", ", names);
        }

        private static Color MeshTint(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
