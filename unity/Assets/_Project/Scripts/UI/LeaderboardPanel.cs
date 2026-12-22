using FishingPOV.Core;
using FishingPOV.Online;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>
    /// Bảng xếp hạng: 3 tab (Tổng cá / Cá to nhất / Tuần này), mỗi người 1 dòng,
    /// top 3 có huy hiệu vàng-bạc-đồng, dòng của mình được tô sáng, hạng của mình ghim ở dưới.
    /// Offline vẫn xem được bản tải gần nhất.
    /// </summary>
    public class LeaderboardPanel : MonoBehaviour
    {
        public UITheme theme;
        public CanvasGroup root;
        public RectTransform window;
        public RectTransform listContent;
        public TMP_Text statusText;
        public TMP_Text myRankText;
        public Button[] tabButtons = new Button[3];
        public int limit = 50;

        private static readonly string[] Boards = { BoardType.TotalCatches, BoardType.Biggest, BoardType.Weekly };
        private int _tab;

        private static readonly Color Gold = new Color(1f, 0.76f, 0.12f), Silver = new Color(0.68f, 0.74f, 0.8f), Bronze = new Color(0.82f, 0.5f, 0.26f);
        private static readonly Color MeHighlight = new Color(1f, 0.86f, 0.6f);

        private void Awake()
        {
            UIFactory.UseTheme(theme);
            if (root) { root.alpha = 0f; root.gameObject.SetActive(false); }
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int idx = i;
                if (tabButtons[i]) tabButtons[i].onClick.AddListener(() => { _tab = idx; Refresh(); });
            }
        }

        public void Open()
        {
            root.gameObject.SetActive(true);
            UIAnim.Fade(this, root, 1f, 0.2f);
            UIAnim.Pop(this, window, 0.35f, 0.85f);
            Refresh();
        }

        public void Close() => UIAnim.Fade(this, root, 0f, 0.15f, true);

        public void Refresh()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (!tabButtons[i]) continue;
                bool on = i == _tab;
                UIFactory.SetButtonColor(tabButtons[i], on ? theme.accent : theme.tabOff, on ? theme.text : theme.textDark);
            }

            var board = Boards[_tab];
            var cached = GameServices.Leaderboard.GetCached(board);
            if (cached != null) Render(cached, "Đang cập nhật...");
            else { UIFactory.Clear(listContent); SetStatus("Đang tải..."); myRankText.text = ""; }

            GameBootstrap.RequestSync(); // đẩy cá mới lên trước để thứ hạng chính xác hơn
            GameBootstrap.Run(GameServices.Leaderboard.Fetch(board, null, limit, (data, err) =>
            {
                if (Boards[_tab] != board) return; // người dùng đã đổi tab
                if (data == null)
                {
                    UIFactory.Clear(listContent);
                    SetStatus(err == "Chưa cấu hình backend"
                        ? "Bảng xếp hạng cần kết nối server.\nXem README mục 2 để bật Firebase."
                        : err ?? "Không có dữ liệu");
                    return;
                }
                Render(data, err);
            }));
        }

        private void SetStatus(string s)
        {
            statusText.text = s;
            statusText.gameObject.SetActive(!string.IsNullOrEmpty(s));
        }

        private void Render(LeaderboardData d, string note)
        {
            UIFactory.Clear(listContent);
            bool isWeight = Boards[_tab] == BoardType.Biggest;
            string myId = GameServices.Profile.playerId;

            if (d.entries.Count == 0) SetStatus("Chưa có ai trên bảng. Hãy là người đầu tiên!");
            else SetStatus(note);

            foreach (var e in d.entries)
            {
                bool me = !string.IsNullOrEmpty(myId) && e.playerId == myId;
                var row = UIFactory.Framed(listContent, "Row", theme, me ? MeHighlight : theme.panelLight, me ? theme.accent : theme.cardBorder, me ? 5f : 4f, 1.1f);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 112;

                Color medal = e.rank == 1 ? Gold : e.rank == 2 ? Silver : e.rank == 3 ? Bronze : theme.neutral;
                var badge = UIFactory.Disc(row.transform, "Rank", theme, medal, 5f);
                badge.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(80, 80));
                UIFactory.Label(badge.transform, "N", e.rank.ToString(), e.rank > 99 ? 24 : 34, theme.text, TextAlignmentOptions.Center, FontStyles.Bold, true)
                    .rectTransform.Stretch(0, 0, 0, 4);

                string sub = isWeight && !string.IsNullOrEmpty(e.speciesId) ? SpeciesName(e.speciesId) : "";
                var nameT = UIFactory.Label(row.transform, "Name", me ? e.displayName + "  <size=70%>(bạn)</size>" : e.displayName, 32,
                    theme.textDark, TextAlignmentOptions.Left, FontStyles.Bold);
                nameT.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(118, string.IsNullOrEmpty(sub) ? 0 : 14), new Vector2(460, 46));
                if (!string.IsNullOrEmpty(sub))
                    UIFactory.Label(row.transform, "Sub", sub, 22, theme.textDarkDim, TextAlignmentOptions.Left, FontStyles.Bold)
                        .rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(118, -22), new Vector2(460, 32));

                string val = isWeight ? $"{e.value / 1000f:0.00} kg" : $"{e.value:N0} cá";
                UIFactory.Label(row.transform, "Value", val, 34, theme.accent, TextAlignmentOptions.Right, FontStyles.Bold, true)
                    .rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(270, 50));
            }

            myRankText.text = d.me != null
                ? $"Hạng của bạn: <color={UITheme.Hex(theme.accent)}><b>#{d.me.rank}</b></color>   ({(isWeight ? $"{d.me.value / 1000f:0.00} kg" : $"{d.me.value:N0} cá")})"
                : string.IsNullOrEmpty(myId) ? "Câu cá khi có mạng để lên bảng xếp hạng" : "Bạn chưa có thứ hạng ở bảng này";
        }

        private static string SpeciesName(string id)
        {
            var sp = GameServices.Db.GetSpecies(id);
            return sp ? sp.displayName : id;
        }
    }
}
