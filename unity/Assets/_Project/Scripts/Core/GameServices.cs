using System;
using FishingPOV.Data;
using FishingPOV.Online;
using FishingPOV.Progression;
using FishingPOV.Save;

namespace FishingPOV.Core
{
    /// <summary>
    /// Điểm truy cập toàn cục tới các service (khởi tạo bởi GameBootstrap).
    /// Giữ đơn giản cho giai đoạn đầu; khi dự án lớn có thể chuyển sang DI (VContainer/Zenject).
    /// </summary>
    public static class GameServices
    {
        public static bool Ready { get; internal set; }

        public static GameDatabase Db { get; internal set; }
        public static BackendConfig Backend { get; internal set; }
        public static PlayerProfile Profile { get; internal set; }
        public static SaveSystem Save { get; internal set; }
        public static ProgressionService Progression { get; internal set; }
        public static AuthService Auth { get; internal set; }
        public static SyncService Sync { get; internal set; }
        public static LeaderboardService Leaderboard { get; internal set; }

        public static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static void SaveNow()
        {
            if (Save != null && Profile != null) Save.Save(Profile);
        }
    }
}
