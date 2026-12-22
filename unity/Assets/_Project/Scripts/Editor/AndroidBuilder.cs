#if UNITY_EDITOR
using System.IO;
using FishingPOV.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FishingPOV.EditorTools
{
    /// <summary>
    /// Build APK chỉ bằng 1 lần bấm:
    ///  - "FishingPOV/4. Build APK để test"           -> ra file Builds/Android/CauCaThungLung.apk (mở sẵn thư mục)
    ///  - "FishingPOV/5. Build và cài lên điện thoại" -> build rồi tự cài + mở game trên máy đang cắm USB
    /// Tự lo: tạo dữ liệu mẫu, dựng scene nếu chưa có, bật Depth Texture, chỉnh Player Settings cho bản test.
    /// Yêu cầu: Unity Hub đã cài module "Android Build Support" (kèm OpenJDK + Android SDK & NDK Tools).
    /// </summary>
    public static class AndroidBuilder
    {
        private const string OutDir = "Builds/Android";
        private const string ApkName = "CauCaThungLung.apk";
        private const string DefaultPackage = "com.fishingpov.cauca";
        private const string DefaultProductName = "Câu Cá Thung Lũng";

        [MenuItem("FishingPOV/4. Build APK để test (Android)", priority = 20)]
        public static void BuildApk() => Build(false);

        [MenuItem("FishingPOV/5. Build và cài lên điện thoại (USB)", priority = 21)]
        public static void BuildAndRun() => Build(true);

        private static void Build(bool installOnDevice)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Chưa cài Android Build Support",
                    "Mở Unity Hub → Installs → bánh răng của bản Unity này → Add modules →\n" +
                    "tích \"Android Build Support\" + \"OpenJDK\" + \"Android SDK & NDK Tools\".\n\n" +
                    "Cài xong, mở lại project rồi bấm lại menu này.", "OK");
                return;
            }
            if (TMPro.TMP_Settings.defaultFontAsset == null)
            {
                EditorUtility.DisplayDialog("Thiếu font chữ",
                    "Chưa import TextMeshPro Essentials nên game sẽ không hiện chữ.\n\n" +
                    "Vào Window → TextMeshPro → Import TMP Essential Resources, sau đó bấm lại menu này.", "OK");
                return;
            }

            // 1. Dữ liệu + scene
            if (AssetDatabase.LoadAssetAtPath<GameDatabase>(SampleContentCreator.Root + "/GameDatabase.asset") == null)
                SampleContentCreator.Create();
            if (!File.Exists(SceneBuilder.ScenePath))
            {
                SceneBuilder.Build();
                if (!File.Exists(SceneBuilder.ScenePath)) return; // người dùng hủy hoặc lỗi
            }
            SceneBuilder.EnableDepthTexture(); // nước trên mobile cần Depth Texture

            // 2. Player Settings cho bản test (chỉ ghi đè giá trị mặc định của Unity, không đè giá trị bạn đã tự đặt)
            var android = NamedBuildTarget.Android;
            if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName.StartsWith("My project"))
                PlayerSettings.productName = DefaultProductName;
            if (PlayerSettings.companyName == "DefaultCompany") PlayerSettings.companyName = "FishingPOV";
            var id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.Contains("DefaultCompany")) PlayerSettings.SetApplicationIdentifier(android, DefaultPackage);
            SceneBuilder.ApplyLandscapeOrientation();
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;
            EditorUserBuildSettings.buildAppBundle = false; // ra .apk (không phải .aab)
            AssetDatabase.SaveAssets();

            // 3. Build
            Directory.CreateDirectory(OutDir);
            var path = Path.Combine(OutDir, ApkName);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = installOnDevice ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };

            Debug.Log("[FishingPOV] Bắt đầu build APK... Lần đầu (IL2CPP) có thể mất 10-20 phút.");
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                float mb = summary.totalSize / (1024f * 1024f);
                Debug.Log($"[FishingPOV] Build xong: {Path.GetFullPath(path)} ({mb:0.0} MB, {summary.totalTime.TotalMinutes:0.0} phút)");
                if (!installOnDevice) EditorUtility.RevealInFinder(path);
                EditorUtility.DisplayDialog("Build thành công",
                    installOnDevice
                        ? "Game đã được cài và mở trên điện thoại đang cắm USB."
                        : $"File: {path}\nDung lượng: {mb:0.0} MB\n\nChép file .apk sang điện thoại (Zalo/Drive/cáp), mở ra và cho phép\n\"cài ứng dụng từ nguồn không xác định\".",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Build thất bại",
                    $"Kết quả: {summary.result}, {summary.totalErrors} lỗi.\nXem chi tiết trong cửa sổ Console (Window → General → Console).", "OK");
            }
        }
    }
}
#endif
