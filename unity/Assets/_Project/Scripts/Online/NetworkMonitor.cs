using UnityEngine;

namespace FishingPOV.Online
{
    /// <summary>
    /// Kiểm tra nhanh có mạng hay không. internetReachability chỉ biết máy có kết nối Wi-Fi/4G,
    /// không đảm bảo ra được Internet -> request thật vẫn có thể lỗi, SyncService tự xử lý.
    /// </summary>
    public static class NetworkMonitor
    {
        /// <summary>Bật để giả lập mất mạng khi test trong Editor.</summary>
        public static bool ForceOffline;

        public static bool IsOnline =>
            !ForceOffline && Application.internetReachability != NetworkReachability.NotReachable;
    }
}
