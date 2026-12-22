using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace FishingPOV.EditorTools
{
    /// <summary>
    /// Build bản WebGL từ chính project Unity (chạy trong trình duyệt, màn ngang).
    /// Kết quả ở Builds/WebGL: mở bằng web server (không mở trực tiếp file index.html được),
    /// ví dụ: cd Builds/WebGL && python -m http.server 8000 rồi vào http://localhost:8000
    /// Ghi chú: đồng bộ Firebase dùng UnityWebRequest nên vẫn chạy trên WebGL (cần bật CORS cho Functions).
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutDir = "Builds/WebGL";

        [MenuItem("FishingPOV/6. Build WebGL (chạy trên trình duyệt)", priority = 6)]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("FishingPOV", "Chưa cài WebGL Build Support.\nUnity Hub → Installs → (bản Unity) → Add modules → WebGL Build Support.", "OK");
                return;
            }
            if (!File.Exists(SceneBuilder.ScenePath)) SceneBuilder.Build();
            SceneBuilder.EnableDepthTexture();

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // dễ host ở mọi nơi; bật Brotli nếu server hỗ trợ
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.defaultWebScreenWidth = 1920;
            PlayerSettings.defaultWebScreenHeight = 1080;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);

            Directory.CreateDirectory(OutDir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(OutDir);
                EditorUtility.DisplayDialog("FishingPOV", "Đã build WebGL vào " + OutDir + ".\nMở bằng web server (vd: python -m http.server) rồi vào trình duyệt.", "OK");
            }
            else EditorUtility.DisplayDialog("FishingPOV", "Build lỗi: xem Console.", "OK");
        }
    }
}
