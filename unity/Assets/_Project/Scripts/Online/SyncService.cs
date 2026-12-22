using System;
using System.Collections;
using System.Collections.Generic;
using FishingPOV.Core;
using FishingPOV.Save;
using UnityEngine;

namespace FishingPOV.Online
{
    /// <summary>
    /// Đẩy các lần câu chưa đồng bộ lên server theo đúng thứ tự seq.
    /// Server tự kiểm tra và tự cộng điểm bảng xếp hạng; client không bao giờ gửi "tổng điểm".
    /// </summary>
    public class SyncService
    {
        [Serializable] private class SubmitReq
        {
            public string displayName;
            public string appVersion;
            public long clientTimeMs;
            public List<CatchRecordDto> records = new List<CatchRecordDto>();
        }

        [Serializable] public class CatchRecordDto
        {
            public long seq; public string id; public long timestampMs;
            public string spotId; public string speciesId; public int weightG; public int lengthMm;
            public string rodId; public string lineId; public string baitId;
            public int waitMs; public int fightMs; public string prevHash; public string hash;

            public static CatchRecordDto From(CatchRecord r) => new CatchRecordDto
            {
                seq = r.seq, id = r.id, timestampMs = r.timestampMs, spotId = r.spotId, speciesId = r.speciesId,
                weightG = r.weightG, lengthMm = r.lengthMm, rodId = r.rodId, lineId = r.lineId, baitId = r.baitId,
                waitMs = r.waitMs, fightMs = r.fightMs, prevHash = r.prevHash, hash = r.hash
            };
        }

        [Serializable] private class RecordResult { public string id; public string status; public string reason; }
        [Serializable] private class SubmitResp
        {
            public List<RecordResult> results = new List<RecordResult>();
            public long serverTimeMs;
            public int totalCatches;
        }

        public bool IsSyncing { get; private set; }
        public string LastError { get; private set; }
        public event Action<int, int> OnSynced; // (accepted, rejected)

        private readonly BackendConfig _cfg;
        private readonly PlayerProfile _p;
        private readonly AuthService _auth;

        public SyncService(BackendConfig cfg, PlayerProfile p, AuthService auth)
        {
            _cfg = cfg; _p = p; _auth = auth;
        }

        public int PendingCount
        {
            get { int n = 0; foreach (var c in _p.catches) if (c.status == CatchStatus.Local) n++; return n; }
        }

        public IEnumerator SyncNow()
        {
            if (IsSyncing || _cfg == null || !_cfg.IsConfigured || !NetworkMonitor.IsOnline) yield break;
            IsSyncing = true;
            LastError = null;
            try
            {
                string token = null;
                yield return _auth.GetIdToken(t => token = t);
                if (token == null) { LastError = "auth"; yield break; }

                int accepted = 0, rejected = 0;
                // Gửi nhiều đợt cho tới khi hết
                for (int guard = 0; guard < 20; guard++)
                {
                    var batch = CatchLedger.Unsynced(_p, _cfg.maxRecordsPerSync);
                    if (batch.Count == 0) break;

                    var req = new SubmitReq
                    {
                        displayName = _p.displayName,
                        appVersion = Application.version,
                        clientTimeMs = GameServices.NowMs
                    };
                    foreach (var r in batch) req.records.Add(CatchRecordDto.From(r));

                    HttpJson.Result res = null;
                    yield return HttpJson.PostJson(_cfg.FunctionUrl("submitCatches"), JsonUtility.ToJson(req), token,
                        _cfg.requestTimeoutSeconds, r => res = r);

                    if (!res.ok)
                    {
                        LastError = $"{res.status} {res.error}";
                        Debug.LogWarning($"[Sync] Lỗi: {LastError} {res.text}");
                        break; // giữ nguyên trạng thái Local, thử lại lần sau
                    }

                    var resp = JsonUtility.FromJson<SubmitResp>(res.text);
                    var byId = new Dictionary<string, CatchRecord>();
                    foreach (var r in batch) byId[r.id] = r;
                    foreach (var rr in resp.results)
                    {
                        if (!byId.TryGetValue(rr.id, out var rec)) continue;
                        rec.status = rr.status;
                        rec.rejectReason = rr.reason;
                        if (rr.status == CatchStatus.Rejected) rejected++; else accepted++;
                    }
                    if (resp.serverTimeMs > 0) _p.serverTimeOffsetMs = resp.serverTimeMs - GameServices.NowMs;

                    // server không trả kết quả cho bản ghi nào -> tránh lặp vô hạn
                    if (resp.results.Count == 0) break;
                }

                _p.lastSyncMs = GameServices.NowMs;
                CatchLedger.Prune(_p);
                GameServices.SaveNow();
                if (accepted + rejected > 0)
                {
                    Debug.Log($"[Sync] Nhận {accepted}, từ chối {rejected}");
                    OnSynced?.Invoke(accepted, rejected);
                }
            }
            finally
            {
                IsSyncing = false;
            }
        }
    }
}
