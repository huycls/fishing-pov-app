using UnityEngine;

namespace FishingPOV.Online
{
    /// <summary>
    /// Cấu hình backend. Lấy thông tin từ Firebase Console:
    /// - Web API Key: Project settings > General > Web API Key
    /// - Functions URL: sau khi deploy, dạng https://asia-southeast1-<project-id>.cloudfunctions.net
    /// Để trống = game chạy offline hoàn toàn, không đồng bộ.
    /// </summary>
    [CreateAssetMenu(menuName = "FishingPOV/Backend Config", fileName = "BackendConfig")]
    public class BackendConfig : ScriptableObject
    {
        public string firebaseApiKey = "";
        public string functionsBaseUrl = "";
        public float syncIntervalSeconds = 60f;
        public int maxRecordsPerSync = 50;
        public int requestTimeoutSeconds = 15;

        public bool IsConfigured => !string.IsNullOrEmpty(firebaseApiKey) && !string.IsNullOrEmpty(functionsBaseUrl);
        public string FunctionUrl(string name) => functionsBaseUrl.TrimEnd('/') + "/" + name;
    }
}
