using System.Collections;
using FishingPOV.Data;
using FishingPOV.Fishing;
using FishingPOV.Online;
using FishingPOV.Progression;
using FishingPOV.Save;
using UnityEngine;

namespace FishingPOV.Core
{
    /// <summary>
    /// Đặt 1 object có component này trong scene đầu tiên. Nó tồn tại xuyên suốt các scene.
    /// Nhiệm vụ: nạp save, tạo service, chạy vòng lặp đồng bộ khi có mạng, lưu khi app vào nền.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        public GameDatabase database;
        public BackendConfig backendConfig;
        [Tooltip("Xóa save mỗi lần Play (chỉ trong Editor) - tiện khi test")]
        public bool resetSaveInEditor;

        private static GameBootstrap _instance;

        private void Awake()
        {
            if (_instance != null) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;

            database.BuildLookups();
            var save = new SaveSystem();
#if UNITY_EDITOR
            if (resetSaveInEditor) save.DeleteAll();
#endif
            var profile = save.Load();
            if (profile == null)
            {
                profile = new PlayerProfile();
                ProgressionService.InitNewProfile(profile, database);
                save.Save(profile);
                Debug.Log($"[Bootstrap] Tạo hồ sơ mới. Save: {save.SavePath}");
            }

            GameServices.Db = database;
            GameServices.Backend = backendConfig;
            GameServices.Save = save;
            GameServices.Profile = profile;
            GameServices.Progression = new ProgressionService(database, profile);
            GameServices.Auth = new AuthService(backendConfig, profile);
            GameServices.Sync = new SyncService(backendConfig, profile, GameServices.Auth);
            GameServices.Leaderboard = new LeaderboardService(backendConfig, GameServices.Auth);
            GameServices.Ready = true;

            Haptics.Enabled = profile.hapticsOn;
            GameServices.Progression.CheckUnlocks();
        }

        private void Start()
        {
            if (_instance == this) StartCoroutine(SyncLoop());
        }

        private IEnumerator SyncLoop()
        {
            var wait = new WaitForSecondsRealtime(backendConfig != null ? backendConfig.syncIntervalSeconds : 60f);
            yield return new WaitForSecondsRealtime(2f);
            while (true)
            {
                if (backendConfig != null && backendConfig.IsConfigured && NetworkMonitor.IsOnline)
                    yield return GameServices.Sync.SyncNow();
                yield return wait;
            }
        }

        /// <summary>Gọi từ UI (nút "Đồng bộ") để ép đồng bộ ngay.</summary>
        public static void RequestSync()
        {
            if (_instance != null && GameServices.Sync != null && !GameServices.Sync.IsSyncing)
                _instance.StartCoroutine(GameServices.Sync.SyncNow());
        }

        public static Coroutine Run(IEnumerator routine) => _instance != null ? _instance.StartCoroutine(routine) : null;

        private void OnApplicationPause(bool paused)
        {
            if (paused) GameServices.SaveNow();
            else RequestSync();
        }

        private void OnApplicationQuit() => GameServices.SaveNow();
    }
}
