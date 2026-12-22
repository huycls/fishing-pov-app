using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FishingPOV.Online
{
    public static class BoardType
    {
        public const string TotalCatches = "total";     // tổng số cá
        public const string Biggest = "biggest";        // con cá nặng nhất (mọi loài)
        public const string Weekly = "weekly";          // số cá trong tuần
        public const string Species = "species";        // cá nặng nhất của 1 loài (cần speciesId)
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public int rank;
        public string playerId;
        public string displayName;
        public long value;          // số cá, hoặc gram
        public string speciesId;
    }

    [Serializable]
    public class LeaderboardData
    {
        public string board;
        public string speciesId;
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
        public LeaderboardEntry me;  // có thể null
        public long fetchedMs;
    }

    /// <summary>Tải bảng xếp hạng; giữ bản cache gần nhất để vẫn xem được khi offline.</summary>
    public class LeaderboardService
    {
        private readonly BackendConfig _cfg;
        private readonly AuthService _auth;
        private readonly Dictionary<string, LeaderboardData> _cache = new Dictionary<string, LeaderboardData>();

        public LeaderboardService(BackendConfig cfg, AuthService auth) { _cfg = cfg; _auth = auth; }

        public LeaderboardData GetCached(string board, string speciesId = null)
            => _cache.TryGetValue(Key(board, speciesId), out var d) ? d : null;

        public IEnumerator Fetch(string board, string speciesId, int limit, Action<LeaderboardData, string> done)
        {
            if (_cfg == null || !_cfg.IsConfigured) { done(null, "Chưa cấu hình backend"); yield break; }
            if (!NetworkMonitor.IsOnline) { done(GetCached(board, speciesId), "Đang offline"); yield break; }

            string token = null;
            if (_auth.IsSignedIn) yield return _auth.GetIdToken(t => token = t);

            var url = $"{_cfg.FunctionUrl("getLeaderboard")}?board={board}&limit={limit}";
            if (!string.IsNullOrEmpty(speciesId)) url += "&speciesId=" + UnityEngine.Networking.UnityWebRequest.EscapeURL(speciesId);

            HttpJson.Result res = null;
            yield return HttpJson.Get(url, token, _cfg.requestTimeoutSeconds, r => res = r);
            if (!res.ok) { done(GetCached(board, speciesId), $"Lỗi {res.status}"); yield break; }

            var data = JsonUtility.FromJson<LeaderboardData>(res.text);
            if (data.me != null && string.IsNullOrEmpty(data.me.playerId)) data.me = null;
            data.fetchedMs = Core.GameServices.NowMs;
            _cache[Key(board, speciesId)] = data;
            done(data, null);
        }

        private static string Key(string b, string s) => b + "|" + (s ?? "");
    }
}
