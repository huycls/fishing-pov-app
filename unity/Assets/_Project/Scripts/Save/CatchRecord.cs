using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace FishingPOV.Save
{
    public static class CatchStatus
    {
        public const string Local = "local";       // chưa gửi lên server
        public const string Accepted = "accepted"; // server đã nhận, tính vào bảng xếp hạng
        public const string Pending = "pending";   // server nghi ngờ, chờ duyệt
        public const string Rejected = "rejected"; // server từ chối
    }

    /// <summary>
    /// 1 lần câu được cá. Mọi số đều là số nguyên (gram, mm, ms) để client C#
    /// và server JS tính hash giống hệt nhau, không lệch do làm tròn số thực.
    /// </summary>
    [Serializable]
    public class CatchRecord
    {
        public long seq;            // số thứ tự tăng dần, bắt đầu từ 1
        public string id;           // GUID
        public long timestampMs;    // Unix ms (UTC) lúc câu được
        public string spotId;
        public string speciesId;
        public int weightG;
        public int lengthMm;
        public string rodId;
        public string lineId;
        public string baitId;
        public int waitMs;          // từ lúc quăng tới lúc giật dính
        public int fightMs;         // thời gian kéo cá
        public string prevHash;
        public string hash;

        // Trường cục bộ, KHÔNG nằm trong hash và KHÔNG gửi lên server
        public int quality;         // FishQuality: 0 Thường, 1 Bạc, 2 Vàng, 3 Bạch kim
        public bool perfect;        // câu hoàn hảo
        public string status = CatchStatus.Local;
        public string rejectReason;

        public float WeightKg => weightG / 1000f;
        public float LengthCm => lengthMm / 10f;

        /// <summary>Chuỗi chuẩn để băm. PHẢI giống hệt hàm canonical() ở backend.</summary>
        public string Canonical()
        {
            var ci = CultureInfo.InvariantCulture;
            return string.Join("|", new[]
            {
                seq.ToString(ci), id, timestampMs.ToString(ci), spotId, speciesId,
                weightG.ToString(ci), lengthMm.ToString(ci),
                rodId, lineId, baitId,
                waitMs.ToString(ci), fightMs.ToString(ci),
                prevHash
            });
        }

        public string ComputeHash() => Sha256Hex(Canonical());

        public static string Sha256Hex(string s)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }

    /// <summary>
    /// Sổ ghi chép dạng chuỗi hash: mỗi bản ghi chứa hash của bản trước.
    /// Sửa/xóa 1 bản ghi ở giữa -> chuỗi gãy -> server phát hiện.
    /// </summary>
    public static class CatchLedger
    {
        public const string GenesisHash = "0000000000000000000000000000000000000000000000000000000000000000";

        /// <summary>Số bản ghi đã đồng bộ được giữ lại trên máy (phần cũ hơn sẽ bị cắt bớt).</summary>
        public const int KeepSyncedRecords = 300;

        public static CatchRecord Append(PlayerProfile p, CatchRecord r)
        {
            r.seq = p.lastSeq + 1;
            r.id = Guid.NewGuid().ToString("N");
            r.prevHash = string.IsNullOrEmpty(p.lastHash) ? GenesisHash : p.lastHash;
            r.hash = r.ComputeHash();
            r.status = CatchStatus.Local;

            p.catches.Add(r);
            p.lastSeq = r.seq;
            p.lastHash = r.hash;
            return r;
        }

        public static List<CatchRecord> Unsynced(PlayerProfile p, int max)
        {
            var list = new List<CatchRecord>();
            foreach (var c in p.catches)
            {
                if (c.status != CatchStatus.Local) continue;
                list.Add(c);
                if (list.Count >= max) break;
            }
            return list;
        }

        /// <summary>Kiểm tra chuỗi trên máy còn nguyên vẹn (debug / phát hiện file save bị sửa).</summary>
        public static bool Verify(PlayerProfile p, out string error)
        {
            error = null;
            for (int i = 0; i < p.catches.Count; i++)
            {
                var c = p.catches[i];
                if (i > 0 && c.prevHash != p.catches[i - 1].hash) { error = $"Gãy chuỗi tại seq {c.seq}"; return false; }
                if (c.ComputeHash() != c.hash) { error = $"Sai hash tại seq {c.seq}"; return false; }
            }
            return true;
        }

        public static void Prune(PlayerProfile p)
        {
            int synced = 0;
            for (int i = p.catches.Count - 1; i >= 0; i--)
            {
                if (p.catches[i].status == CatchStatus.Local) continue;
                synced++;
                if (synced > KeepSyncedRecords) p.catches.RemoveAt(i);
            }
        }
    }
}
