#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using FishingPOV.Data;
using UnityEditor;
using UnityEngine;

namespace FishingPOV.EditorTools
{
    /// <summary>
    /// Xuất thông số cá / bãi / vật phẩm ra JSON cho server dùng để kiểm tra gian lận.
    /// Mỗi khi sửa dữ liệu game: chạy menu này -> chép file vào backend/functions/src/game_data.json -> deploy lại.
    /// </summary>
    public static class GameDataExporter
    {
        [MenuItem("FishingPOV/3. Export Game Data JSON (cho server)", priority = 3)]
        public static void Export()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(SampleContentCreator.Root + "/GameDatabase.asset");
            if (db == null) { EditorUtility.DisplayDialog("FishingPOV", "Không tìm thấy GameDatabase. Chạy bước 1 trước.", "OK"); return; }

            var path = EditorUtility.SaveFilePanel("Lưu game_data.json", Path.GetFullPath(Path.Combine(Application.dataPath, "../..", "backend/functions/src")), "game_data", "json");
            if (string.IsNullOrEmpty(path)) return;

            File.WriteAllText(path, BuildJson(db), new UTF8Encoding(false));
            Debug.Log("[FishingPOV] Đã xuất " + path);
        }

        public static string BuildJson(GameDatabase db)
        {
            var ci = CultureInfo.InvariantCulture;
            string F(float v) => v.ToString("0.###", ci);
            string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            string Arr(IEnumerable<string> items) => "[" + string.Join(", ", items) + "]";

            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"version\": 1,");

            sb.AppendLine("  \"species\": [");
            var list = new List<string>();
            foreach (var s in db.species)
            {
                if (s == null) continue;
                list.Add($"    {{ \"id\": {Q(s.id)}, \"rarity\": {(int)s.rarity}, \"minWeightG\": {Mathf.RoundToInt(s.minWeightKg * 1000)}, \"maxWeightG\": {Mathf.RoundToInt(s.maxWeightKg * 1000)}, \"meanWeightG\": {Mathf.RoundToInt(s.meanWeightKg * 1000)}, \"stdDevG\": {Mathf.RoundToInt(s.stdDevKg * 1000)}, \"lengthFactor\": {F(s.lengthFactor)}, \"activeTime\": {(int)s.activeTime} }}");
            }
            sb.AppendLine(string.Join(",\n", list));
            sb.AppendLine("  ],");

            sb.AppendLine("  \"spots\": [");
            list.Clear();
            foreach (var s in db.spots)
            {
                if (s == null) continue;
                var fish = new List<string>();
                foreach (var e in s.fish) if (e?.species != null && e.weight > 0) fish.Add(Q(e.species.id));
                list.Add($"    {{ \"id\": {Q(s.id)}, \"unlockLevel\": {s.unlockLevel}, \"unlockTotalCatches\": {s.unlockTotalCatches}, \"minBiteWaitMs\": {Mathf.RoundToInt(s.biteWaitRange.x * 1000)}, \"fish\": {Arr(fish)} }}");
            }
            sb.AppendLine(string.Join(",\n", list));
            sb.AppendLine("  ],");

            sb.AppendLine("  \"gear\": [");
            list.Clear();
            foreach (var g in db.AllGear())
            {
                string extra = g is BaitData b ? $", \"biteTimeMul\": {F(b.biteTimeMul)}" : "";
                list.Add($"    {{ \"id\": {Q(g.id)}, \"slot\": {Q(g.Slot.ToString().ToLowerInvariant())}, \"unlockLevel\": {g.unlockLevel}, \"unlockTotalCatches\": {g.unlockTotalCatches}{extra} }}");
            }
            sb.AppendLine(string.Join(",\n", list));
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return sb.ToString();
        }
    }
}
#endif
