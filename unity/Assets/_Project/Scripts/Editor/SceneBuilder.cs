#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using FishingPOV.Core;
using FishingPOV.Data;
using FishingPOV.Environment;
using FishingPOV.Fishing;
using FishingPOV.Online;
using FishingPOV.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace FishingPOV.EditorTools
{
    /// <summary>
    /// Menu "FishingPOV/2. Dựng scene câu cá mẫu": dựng toàn bộ cảnh hồ LOW-POLY phong cách núi rừng + giao diện bằng code.
    ///  - Thung lũng: hồ, cầu gỗ, núi đỉnh nhọn 2 lớp, vách đá khối, thác nước + suối
    ///  - Thông nhiều tầng, cây tán tròn, khóm cỏ cao, đá góc cạnh, khúc gỗ, súng nước
    ///  - Làng gỗ: nhà ván có ống khói bốc khói, hàng rào, lối đá bước, bến nhỏ
    ///  - Ngày/đêm theo giờ thật, mây trôi, chim bay, cá nhảy, đom đóm ban đêm, phấn hoa ban ngày
    ///  - HUD + thẻ cá + cửa hàng + bảng xếp hạng
    /// Mọi mesh được lưu ở Assets/_Project/Art/Meshes. Chạy lại menu sẽ dựng lại từ đầu (đổi seed để ra cảnh khác).
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Fishing_Lake.unity";
        private const string ArtDir = "Assets/_Project/Art";
        private const string MatDir = ArtDir + "/Materials";
        private const string MeshDir = ArtDir + "/Meshes";
        private const string UIDir = ArtDir + "/UI";
        private const int Seed = 42;

        /// <summary>Bật = thêm chút chất Việt (tre, dừa, thuyền + người chèo đội nón lá) vào cảnh núi rừng.</summary>
        private static readonly bool KeepVietnameseTouch = false;

        private static Material _lowPoly, _water, _sky, _glow, _particle, _waterfall;

        // ---- Kiểu đồ họa: Mịn chi tiết (mặc định) hoặc Low-poly phẳng (cũ). Lưu trong EditorPrefs. ----
        private const string SmoothPref = "FishingPOV.SmoothGraphics";
        private const string SmoothMenu = "FishingPOV/Đồ họa mịn chi tiết (bỏ chọn = low-poly phẳng)";

        public static bool SmoothGraphics
        {
            get => EditorPrefs.GetBool(SmoothPref, true);
            set => EditorPrefs.SetBool(SmoothPref, value);
        }

        /// <summary>Game chơi màn hình NGANG (xoay được 2 chiều ngang, không xoay dọc). Dùng chung cho Android và iOS.</summary>
        public static void ApplyLandscapeOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        [MenuItem(SmoothMenu, priority = 20)]
        private static void ToggleSmooth()
        {
            SmoothGraphics = !SmoothGraphics;
            Menu.SetChecked(SmoothMenu, SmoothGraphics);
            if (EditorUtility.DisplayDialog("FishingPOV", "Đã chuyển sang " + (SmoothGraphics ? "đồ họa MỊN chi tiết" : "low-poly PHẲNG") +
                    ".\nDựng lại scene ngay để áp dụng?", "Dựng lại", "Để sau"))
                Build();
        }

        [MenuItem(SmoothMenu, true)]
        private static bool ToggleSmoothValidate()
        {
            Menu.SetChecked(SmoothMenu, SmoothGraphics);
            return true;
        }

        [MenuItem("FishingPOV/2. Dựng scene câu cá mẫu", priority = 2)]
        public static void Build()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(SampleContentCreator.Root + "/GameDatabase.asset");
            if (db == null) { SampleContentCreator.Create(); db = AssetDatabase.LoadAssetAtPath<GameDatabase>(SampleContentCreator.Root + "/GameDatabase.asset"); }
            var cfg = AssetDatabase.LoadAssetAtPath<BackendConfig>(SampleContentCreator.Root + "/BackendConfig.asset");

            if (Shader.Find("FishingPOV/LowPoly") == null || GraphicsSettings.currentRenderPipeline == null)
            {
                EditorUtility.DisplayDialog("FishingPOV", "Cần project URP (template Universal 3D) và thư mục Assets/_Project/Shaders.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (var d in new[] { MatDir, MeshDir, UIDir, Path.GetDirectoryName(ScenePath) }) Directory.CreateDirectory(d);
            LowPolyFactory.SmoothMode = SmoothGraphics;
            ApplyLandscapeOrientation();
            AssetDatabase.Refresh();

            try
            {
                EditorUtility.DisplayProgressBar("FishingPOV", "Tạo vật liệu...", 0.05f);
                CreateMaterials();
                EnableDepthTexture();
                var theme = CreateTheme();

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                EditorUtility.DisplayProgressBar("FishingPOV", "Dựng địa hình và mặt nước...", 0.15f);
                var env = new GameObject("Environment").transform;
                var dayNight = BuildSkyAndLight(env);
                BuildTerrainAndWater(env);

                EditorUtility.DisplayProgressBar("FishingPOV", "Trồng thông, xếp vách đá, dựng làng gỗ...", 0.35f);
                var nightObjects = new List<GameObject>();
                BuildVegetation(env);
                var chimneys = BuildStructures(env, nightObjects);

                EditorUtility.DisplayProgressBar("FishingPOV", "Thêm sự sống: mây, chim, cá nhảy, đom đóm...", 0.6f);
                var dayObjects = new List<GameObject>();
                BuildLife(env, dayObjects, nightObjects, chimneys);
                var toggle = env.gameObject.AddComponent<DayNightToggle>();
                toggle.dayOnly = dayObjects.ToArray();
                toggle.nightOnly = nightObjects.ToArray();

                EditorUtility.DisplayProgressBar("FishingPOV", "Dựng tay, cần, phao...", 0.75f);
                var cam = BuildCameraAndRig(out var rig, out var bobber, out var line);
                BuildPostProcessing();

                var systems = new GameObject("Systems");
                var boot = systems.AddComponent<GameBootstrap>();
                boot.database = db;
                boot.backendConfig = cfg;
                var input = systems.AddComponent<FishingInput>();
                var ctrl = systems.AddComponent<FishingController>();
                ctrl.input = input;
                ctrl.rodRig = rig;
                ctrl.bobber = bobber;
                ctrl.lineVisual = line;
                ctrl.playerOrigin = cam.transform;

                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

                EditorUtility.DisplayProgressBar("FishingPOV", "Dựng giao diện...", 0.9f);
                BuildUI(ctrl, theme);

                Selection.activeGameObject = dayNight.gameObject;
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuildSettings(ScenePath);
                AssetDatabase.SaveAssets();
                Debug.Log("[FishingPOV] Đã dựng scene low-poly: " + ScenePath +
                          "\nMẹo: chọn object Environment/DayNight, đổi Mode = Accelerated để xem ngày/đêm trôi nhanh.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // =====================================================================
        // VẬT LIỆU / ASSET
        // =====================================================================
        private static void CreateMaterials()
        {
            _lowPoly = Mat("LowPoly", "FishingPOV/LowPoly");
            _water = Mat("Water", "FishingPOV/LowPolyWater");
            _sky = Mat("Sky", "FishingPOV/GradientSky");
            _glow = Mat("WindowGlow", "Universal Render Pipeline/Unlit");
            _glow.SetColor("_BaseColor", new Color(1f, 0.78f, 0.38f) * 1.6f);
            _particle = Mat("Particle", "Universal Render Pipeline/Particles/Unlit");
            _particle.SetColor("_BaseColor", Color.white);
            // Hạt trong suốt (khói, hơi nước, đom đóm mờ dần)
            _particle.SetFloat("_Surface", 1f);
            _particle.SetFloat("_Blend", 0f);
            _particle.SetOverrideTag("RenderType", "Transparent");
            _particle.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            _particle.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            _particle.SetFloat("_ZWrite", 0f);
            _particle.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _particle.renderQueue = (int)RenderQueue.Transparent;
            _waterfall = Mat("Waterfall", "FishingPOV/Waterfall");

            // Tông núi rừng: bóng đổ nhạt ngả xanh, nước xanh ngọc trong
            _lowPoly.SetColor("_ShadowTint", new Color(0.62f, 0.68f, 0.82f));
            _lowPoly.SetFloat("_RimStrength", 0.1f);
            bool smooth = SmoothGraphics;
            _lowPoly.SetFloat("_Detail", smooth ? 1f : 0f);
            _lowPoly.SetFloat("_Wrap", smooth ? 0.3f : 0f);
            _lowPoly.SetFloat("_DetailFade", 60f);
            _lowPoly.SetColor("_GroundTint", smooth ? new Color(0.72f, 0.66f, 0.55f) : new Color(1f, 1f, 1f));
            _water.SetFloat("_Smooth", smooth ? 1f : 0f);
            _water.SetFloat("_NormalNoise", 0.25f);
            _water.SetColor("_ShallowColor", new Color(0.45f, 0.86f, 0.78f, 0.6f));
            _water.SetColor("_DeepColor", new Color(0.12f, 0.46f, 0.52f, 0.93f));
            _water.SetColor("_FresnelColor", new Color(0.78f, 0.9f, 0.96f));
            AssetDatabase.SaveAssets();
        }

        private static Material Mat(string name, string shader)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (sh != null) m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Mesh SaveMesh(Mesh m)
        {
            var path = $"{MeshDir}/{m.name}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Nước cần Depth Texture để tính độ sâu / bọt mép bờ.</summary>
        public static void EnableDepthTexture()
        {
            var assets = new HashSet<RenderPipelineAsset> { GraphicsSettings.defaultRenderPipeline };
            for (int i = 0; i < QualitySettings.count; i++) assets.Add(QualitySettings.GetRenderPipelineAssetAt(i));
            foreach (var a in assets)
                if (a is UniversalRenderPipelineAsset urp)
                {
                    urp.supportsCameraDepthTexture = true;
                    EditorUtility.SetDirty(urp);
                }
        }

        private static UITheme CreateTheme()
        {
            // Luôn tạo lại để nhận bảng màu mới (chỉnh màu lâu dài thì sửa giá trị mặc định trong UITheme.cs)
            var path = SampleContentCreator.Root + "/UITheme.asset";
            if (AssetDatabase.LoadAssetAtPath<UITheme>(path) != null) AssetDatabase.DeleteAsset(path);
            var th = ScriptableObject.CreateInstance<UITheme>();
            AssetDatabase.CreateAsset(th, path);
            th.rounded = MakeSprite("Rounded", 96, 30f, 34);
            th.circle = MakeSprite("Circle", 128, 64f, 0);

            // Font hoạt hình: lấy TMP Font Asset đầu tiên trong Assets/_Project/Fonts (nếu có)
            if (Directory.Exists("Assets/_Project/Fonts"))
            {
                var guids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets/_Project/Fonts" });
                if (guids.Length > 0) th.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            th.outlineMaterial = CreateOutlineMaterial(th);
            EditorUtility.SetDirty(th);
            return th;
        }

        /// <summary>Material chữ trắng viền nâu đậm + bóng đổ, dựa trên material của font đang dùng.</summary>
        private static Material CreateOutlineMaterial(UITheme th)
        {
            var font = th.font != null ? th.font : TMP_Settings.defaultFontAsset;
            if (font == null || font.material == null)
            {
                Debug.LogWarning("[FishingPOV] Chưa có font TMP (Import TMP Essential Resources) -> chữ sẽ không có viền.");
                return null;
            }
            var path = UIDir + "/TextOutline.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            ShaderUtilities.GetShaderPropertyIDs();
            var m = new Material(font.material) { name = "TextOutline" };
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
            m.SetColor(ShaderUtilities.ID_OutlineColor, th.outline);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.1f, 0.06f, 0.03f, 0.7f));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.05f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Vẽ sprite bo góc khử răng cưa rồi lưu PNG, đặt viền 9-slice.</summary>
        private static Sprite MakeSprite(string name, int size, float radius, int border)
        {
            var path = $"{UIDir}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                    byte a = (byte)(Mathf.Clamp01(0.5f - outside) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.spritePixelsPerUnit = 100;
            imp.spriteBorder = new Vector4(border, border, border, border);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // =====================================================================
        // MÔI TRƯỜNG
        // =====================================================================
        private static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, float scale = 1f,
            bool isStatic = true, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;   // các nhóm cha đều ở gốc tọa độ -> local = world
            go.transform.localRotation = rot;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static DayNightCycle BuildSkyAndLight(Transform env)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(env, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;

            RenderSettings.skybox = _sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 330f;

            var dnGo = new GameObject("DayNight");
            dnGo.transform.SetParent(env, false);
            var dn = dnGo.AddComponent<DayNightCycle>();
            dn.sun = sun;
            dn.skyMaterial = _sky;
            dn.keys = DayNightCycle.DefaultKeys();

            var water = new GameObject("WaterSurface");
            water.transform.SetParent(env, false);
            water.AddComponent<WaterSurface>();
            return dn;
        }

        private static void BuildTerrainAndWater(Transform env)
        {
            Obj("Terrain", env, SaveMesh(LowPolyFactory.Terrain()), _lowPoly, Vector3.zero, Quaternion.identity);
            Obj("Water", env, SaveMesh(LowPolyFactory.WaterGrid(75, 200f, -55f, 152f)), _water, Vector3.zero, Quaternion.identity, 1f, false, false);
            Obj("Dock", env, SaveMesh(LowPolyFactory.Dock()), _lowPoly, Vector3.zero, Quaternion.identity);

            // Núi đỉnh nhọn bao quanh nửa phía trước, xếp 2 lớp xa/gần cho có chiều sâu
            var rng = new System.Random(Seed);
            var mountains = new GameObject("Mountains").transform;
            mountains.SetParent(env, false);
            int count = 18;
            for (int i = 0; i < count; i++)
            {
                float ang = Mathf.Lerp(-115f, 115f, i / (float)(count - 1)) + R(rng, -5f, 5f);
                bool far = i % 2 == 0;
                float dist = far ? R(rng, 215f, 260f) : R(rng, 165f, 195f);
                var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                var pos = new Vector3(LakeShape.Center.x, 0, LakeShape.Center.y * 0.6f) + dir * dist;
                float h = far ? R(rng, 55f, 85f) : R(rng, 30f, 55f);
                var mesh = SaveMesh(LowPolyFactory.Mountain(Seed + i, h, R(rng, 40f, 65f), h > 66f));
                Obj("Mountain", mountains, mesh, _lowPoly, pos, Quaternion.Euler(0, R(rng, 0, 360), 0), 1f, true, false);
            }

            // Vách đá khối trên sườn đồi hai bên thung lũng (mặt vách hướng ra hồ)
            var cliffs = new GameObject("Cliffs").transform;
            cliffs.SetParent(env, false);
            int placed = 0;
            for (int attempt = 0; attempt < 300 && placed < 18; attempt++)
            {
                var p = LakeShape.RandomPoint(rng, 1.25f, 1.8f, 25f);
                if (LakeShape.IsReserved(p.x, p.z, 8f)) continue;
                var toLake = new Vector3(LakeShape.Center.x - p.x, 0, LakeShape.Center.y - p.z).normalized;
                p.y = LakeShape.Height(p.x, p.z) - 0.8f;
                var mesh = SaveMesh(LowPolyFactory.RockCliff(Seed + 50 + placed, R(rng, 8f, 16f), R(rng, 4f, 9f), R(rng, 4f, 7f)));
                Obj("Cliff", cliffs, mesh, _lowPoly, p, Quaternion.LookRotation(-toLake) * Quaternion.Euler(0, R(rng, -20, 20), 0), 1f);
                placed++;
            }

            // Thác nước: 2 vách lớn kẹp hai bên + 1 vách phía sau, dòng thác đổ xuống chân suối
            var wb = LakeShape.WaterfallBase;
            var wt = LakeShape.WaterfallTop;
            float topY = LakeShape.Height(wt.x, wt.y) + 0.4f;
            var fallDir = new Vector3(wb.x - wt.x, 0, wb.y - wt.y).normalized;
            var fallRot = Quaternion.LookRotation(-fallDir);
            var side = Vector3.Cross(Vector3.up, fallDir);
            var topPos = new Vector3(wt.x, topY, wt.y);
            float cliffH = topY + 1.5f;
            foreach (float s in new[] { -1f, 1f })
            {
                var cp = new Vector3(wt.x, -0.8f, wt.y) + side * s * 6.5f - fallDir * 1.5f;
                var mesh = SaveMesh(LowPolyFactory.RockCliff(Seed + 90 + (int)(s + 1), 9f, cliffH, 6f));
                Obj("WaterfallCliff", cliffs, mesh, _lowPoly, cp, fallRot * Quaternion.Euler(0, s * 12f, 0), 1f);
            }
            var backCliff = SaveMesh(LowPolyFactory.RockCliff(Seed + 95, 10f, cliffH - 1.2f, 7f));
            Obj("WaterfallCliffBack", cliffs, backCliff, _lowPoly, new Vector3(wt.x, -0.8f, wt.y) - fallDir * 4.5f, fallRot, 1f);

            Obj("Waterfall", env, SaveMesh(LowPolyFactory.Waterfall(topPos, new Vector3(wb.x, 0.05f, wb.y), 3.2f)), _waterfall,
                Vector3.zero, Quaternion.identity, 1f, false, false);
        }

        private static void BuildVegetation(Transform env)
        {
            var rng = new System.Random(Seed + 1);
            var root = new GameObject("Vegetation").transform;
            root.SetParent(env, false);

            // Biến thể cho mỗi loại cây
            var variants = new Dictionary<LowPolyFactory.TreeKind, Mesh[]>();
            Mesh[] Variants(LowPolyFactory.TreeKind k, int n)
            {
                if (variants.TryGetValue(k, out var v)) return v;
                v = new Mesh[n];
                for (int i = 0; i < n; i++) v[i] = SaveMesh(LowPolyFactory.Tree(k, Seed * 10 + (int)k * 100 + i));
                variants[k] = v;
                return v;
            }

            void Plant(LowPolyFactory.TreeKind k, Vector3 p, float scale)
            {
                var arr = Variants(k, k == LowPolyFactory.TreeKind.PineTiered ? 6 : 4);
                p.y = LakeShape.Height(p.x, p.z) - 0.1f;
                Obj(k.ToString(), root, arr[rng.Next(arr.Length)], _lowPoly, p, Quaternion.Euler(0, R(rng, 0, 360), 0), scale);
            }

            // Cây trên bờ và sườn đồi: thông nhiều tầng là chủ đạo
            int placed = 0;
            for (int attempt = 0; attempt < 900 && placed < 150; attempt++)
            {
                var p = LakeShape.RandomPoint(rng, 1.05f, 1.9f, -4f);
                if (Mathf.Abs(p.x) < 6f && p.z < 6f) continue; // chừa chỗ quanh cầu gỗ
                if (LakeShape.IsReserved(p.x, p.z, 2.5f)) continue;
                float d = LakeShape.Dist(p.x, p.z);
                double roll = rng.NextDouble();
                LowPolyFactory.TreeKind kind = d > 1.45f
                    ? (roll < 0.8 ? LowPolyFactory.TreeKind.PineTiered : LowPolyFactory.TreeKind.Lollipop)
                    : (roll < 0.55 ? LowPolyFactory.TreeKind.PineTiered : roll < 0.85 ? LowPolyFactory.TreeKind.Lollipop : LowPolyFactory.TreeKind.Bush);
                Plant(kind, p, R(rng, 0.8f, 1.3f));
                placed++;
            }
            // Vài cây thông lớn đứng quanh làng và hai bên suối
            foreach (var f in LakeShape.Flats)
                for (int i = 0; i < 7; i++)
                {
                    float a = R(rng, 0, Mathf.PI * 2f);
                    var p = new Vector3(f.x + Mathf.Cos(a) * f.z * R(rng, 0.95f, 1.3f), 0, f.y + Mathf.Sin(a) * f.z * R(rng, 0.95f, 1.3f));
                    if (LakeShape.IsWater(p.x, p.z, -0.04f)) continue;
                    Plant(LowPolyFactory.TreeKind.PineTiered, p, R(rng, 1.1f, 1.45f));
                }

            if (KeepVietnameseTouch)
                for (int i = 0; i < 10; i++)
                {
                    var p = LakeShape.RandomPoint(rng, 1.05f, 1.25f, 10f);
                    if (LakeShape.IsReserved(p.x, p.z, 2f)) continue;
                    Plant(i % 2 == 0 ? LowPolyFactory.TreeKind.Bamboo : LowPolyFactory.TreeKind.Palm, p, R(rng, 0.9f, 1.1f));
                }

            // Tảng đá góc cạnh ven hồ + dọc hai bờ suối
            var rockMeshes = new Mesh[6];
            for (int i = 0; i < rockMeshes.Length; i++) rockMeshes[i] = SaveMesh(LowPolyFactory.Rock(Seed + 200 + i));
            void Rock(Vector3 p, float s)
            {
                p.y = LakeShape.Height(p.x, p.z) - 0.25f * s;
                Obj("Rock", root, rockMeshes[rng.Next(rockMeshes.Length)], _lowPoly, p, Quaternion.Euler(0, R(rng, 0, 360), 0), s);
            }
            for (int i = 0; i < 42; i++)
            {
                var p = LakeShape.RandomPoint(rng, 0.93f, 1.3f, 2f);
                if (LakeShape.IsReserved(p.x, p.z, 0.5f)) continue;
                Rock(p, LakeShape.Dist(p.x, p.z) < 1f ? R(rng, 0.9f, 1.7f) : R(rng, 0.5f, 1.4f));
            }
            for (int i = 0; i < LakeShape.Stream.Length - 1; i++)
                for (int k = 0; k < 3; k++)
                {
                    var a = LakeShape.Stream[i]; var b = LakeShape.Stream[i + 1];
                    var pt = Vector2.Lerp(a, b, R(rng, 0f, 1f));
                    var n = new Vector2(-(b - a).y, (b - a).x).normalized * (k % 2 == 0 ? 1 : -1) * (LakeShape.StreamHalfWidth + R(rng, 0.3f, 1.5f));
                    Rock(new Vector3(pt.x + n.x, 0, pt.y + n.y), R(rng, 0.5f, 1.1f));
                }

            // Khúc gỗ đổ
            for (int i = 0; i < 6; i++)
            {
                var p = LakeShape.RandomPoint(rng, 1.03f, 1.35f, 8f);
                if (LakeShape.IsReserved(p.x, p.z, 1f)) continue;
                p.y = LakeShape.Height(p.x, p.z) - 0.08f;
                Obj("Log", root, SaveMesh(LowPolyFactory.Log(Seed + 250 + i)), _lowPoly, p, Quaternion.Euler(R(rng, -4, 4), R(rng, 0, 360), 0), 1f);
            }

            // Khóm cỏ cao: hai bên cầu gỗ (tiền cảnh), ven bờ hồ, quanh suối và làng
            var grass = new Mesh[6];
            for (int i = 0; i < grass.Length; i++) grass[i] = SaveMesh(LowPolyFactory.GrassTuft(Seed + 300 + i));
            void Tuft(Vector3 p, float s)
            {
                p.y = Mathf.Min(LakeShape.Height(p.x, p.z), 0.15f) - 0.1f;
                if (p.y < -0.9f) return; // nước quá sâu
                Obj("Grass", root, grass[rng.Next(grass.Length)], _lowPoly, p, Quaternion.Euler(0, R(rng, 0, 360), 0), s, true, false);
            }
            for (int i = 0; i < 26; i++) Tuft(new Vector3((i % 2 == 0 ? -1 : 1) * R(rng, 2.4f, 8f), 0, R(rng, -1f, 6f)), R(rng, 0.9f, 1.4f));
            for (int i = 0; i < 110; i++) { var p = LakeShape.RandomPoint(rng, 0.97f, 1.12f, -3f); Tuft(p, R(rng, 0.8f, 1.3f)); }
            for (int i = 0; i < 30; i++)
            {
                var a = LakeShape.Stream[rng.Next(LakeShape.Stream.Length)];
                Tuft(new Vector3(a.x + R(rng, -6f, 6f), 0, a.y + R(rng, -5f, 5f)), R(rng, 0.8f, 1.2f));
            }

            // Sậy có bông ở mép nước
            var reedMeshes = new Mesh[3];
            for (int i = 0; i < reedMeshes.Length; i++) reedMeshes[i] = SaveMesh(LowPolyFactory.Reeds(Seed + 320 + i));
            for (int i = 0; i < 22; i++)
            {
                var p = LakeShape.RandomPoint(rng, 0.94f, 1.0f, 4f);
                p.y = Mathf.Min(LakeShape.Height(p.x, p.z), 0.1f) - 0.3f;
                if (p.y < -1.1f) continue;
                Obj("Reeds", root, reedMeshes[rng.Next(reedMeshes.Length)], _lowPoly, p, Quaternion.Euler(0, R(rng, 0, 360), 0), R(rng, 0.8f, 1.2f), true, false);
            }

            // Súng / sen nổi (2 đám nhỏ)
            var lotusPads = new Mesh[3];
            var lotusFlowers = new Mesh[2];
            for (int i = 0; i < 3; i++) lotusPads[i] = SaveMesh(LowPolyFactory.Lotus(Seed + 400 + i, false));
            for (int i = 0; i < 2; i++) lotusFlowers[i] = SaveMesh(LowPolyFactory.Lotus(Seed + 410 + i, true));
            var lotusRoot = new GameObject("WaterLilies").transform;
            lotusRoot.SetParent(env, false);
            foreach (var center in new[] { new Vector3(-13f, 0, 13f), new Vector3(19f, 0, 30f) })
            {
                int n = rng.Next(9, 15);
                for (int i = 0; i < n; i++)
                {
                    var p = center + new Vector3(R(rng, -4.5f, 4.5f), 0, R(rng, -3f, 3f));
                    if (!LakeShape.IsWater(p.x, p.z, 0.04f)) continue;
                    bool flower = rng.NextDouble() < 0.2;
                    var go = Obj("Lily", lotusRoot, flower ? lotusFlowers[rng.Next(2)] : lotusPads[rng.Next(3)], _lowPoly, p,
                        Quaternion.Euler(0, R(rng, 0, 360), 0), R(rng, 0.8f, 1.2f), false, false);
                    var f = go.AddComponent<Floater>();
                    f.heightOffset = 0.01f;
                    f.tiltAmount = 0.8f;
                    f.spinSpeed = R(rng, -2f, 2f);
                }
            }
        }

        /// <summary>Làng gỗ: nhà có ống khói, hàng rào, lối đá bước dẫn xuống bến nhỏ. Trả về vị trí các ống khói.</summary>
        private static List<Vector3> BuildStructures(Transform env, List<GameObject> nightObjects)
        {
            var rng = new System.Random(Seed + 3);
            var root = new GameObject("Village").transform;
            root.SetParent(env, false);
            var chimneys = new List<Vector3>();
            var glowMesh = SaveMesh(LowPolyFactory.CabinWindowGlow());
            var village = LakeShape.Flats[0];
            var vc = new Vector3(village.x, 0, village.y);
            var toLake = new Vector3(LakeShape.Center.x - vc.x, 0, LakeShape.Center.y - vc.z).normalized;
            var right = Vector3.Cross(Vector3.up, toLake);

            // 3 nhà gỗ quay cửa ra hồ
            var offsets = new[] { right * -6.5f - toLake * 1.5f, right * 1f - toLake * 4.5f, right * 7.5f + toLake * 0.5f };
            for (int i = 0; i < offsets.Length; i++)
            {
                var pos = vc + offsets[i];
                pos.y = LakeShape.Height(pos.x, pos.z) - 0.1f;
                var rot = Quaternion.LookRotation(-toLake) * Quaternion.Euler(0, R(rng, -18f, 18f), 0);
                var cabin = Obj("Cabin", root, SaveMesh(LowPolyFactory.Cabin(Seed + 500 + i)), _lowPoly, pos, rot, 1f);
                chimneys.Add(cabin.transform.TransformPoint(LowPolyFactory.CabinChimneyTop));
                var glow = Obj("WindowGlow", cabin.transform, glowMesh, _glow, Vector3.zero, Quaternion.identity, 1f, false, false);
                nightObjects.Add(glow);
            }

            // Hàng rào vòng phía trước làng
            for (int i = 0; i < 4; i++)
            {
                float t = -1.5f + i;
                var start = vc + right * (t * 7f - 2f) + toLake * (7.5f + Mathf.Abs(t) * 0.8f);
                start.y = LakeShape.Height(start.x, start.z) - 0.05f;
                var fenceRot = Quaternion.FromToRotation(Vector3.right, right) * Quaternion.Euler(0, R(rng, -8f, 8f), 0); // mesh hàng rào chạy theo +X
                if (i == 1) continue; // chừa lối đi
                Obj("Fence", root, SaveMesh(LowPolyFactory.Fence(Seed + 520 + i, 6.5f)), _lowPoly, start, fenceRot, 1f);
            }

            // Bến nhỏ: đi từ làng ra hồ tới khi gặp nước
            var shore = vc;
            for (int k = 0; k < 200 && !LakeShape.IsWater(shore.x, shore.z, 0.005f); k++) shore += toLake * 0.5f;
            var pierPos = shore - toLake * 1.2f;
            pierPos.y = 0f;
            Obj("Pier", root, SaveMesh(LowPolyFactory.Dock(5.5f, 1.6f, 0.38f, false, "Pier")), _lowPoly, pierPos + toLake * 2.5f,
                Quaternion.LookRotation(toLake), 1f);

            // Lối đá bước từ giữa làng xuống bến
            var stones = new Mesh[4];
            for (int i = 0; i < stones.Length; i++) stones[i] = SaveMesh(LowPolyFactory.FlatStone(Seed + 540 + i));
            var from = vc - toLake * 1f;
            float len = Vector3.Distance(new Vector3(from.x, 0, from.z), new Vector3(pierPos.x, 0, pierPos.z));
            for (float d = 0; d < len - 0.5f; d += 1.05f)
            {
                var p = from + toLake * d + right * Mathf.Sin(d * 0.35f) * 0.9f;
                p.y = LakeShape.Height(p.x, p.z) - 0.04f;
                Obj("Stone", root, stones[rng.Next(stones.Length)], _lowPoly, p, Quaternion.identity, R(rng, 0.9f, 1.15f), true, false);
            }

            if (KeepVietnameseTouch)
            {
                var boat = Obj("Boat", env, SaveMesh(LowPolyFactory.Boat(Seed + 600)), _lowPoly, new Vector3(-30f, 0, 72f), Quaternion.Euler(0, 90, 0), 1.1f, false);
                var dr = boat.AddComponent<Drifter>();
                dr.velocity = new Vector3(1.1f, 0, 0);
                dr.minX = -48f; dr.maxX = 48f;
                dr.pingPong = true;
                dr.faceDirection = true;
                dr.floatOnWater = true;
            }
            return chimneys;
        }

        private static void BuildLife(Transform env, List<GameObject> dayObjects, List<GameObject> nightObjects, List<Vector3> chimneys)
        {
            var rng = new System.Random(Seed + 7);
            var life = new GameObject("Life").transform;
            life.SetParent(env, false);

            // Mây
            var clouds = new GameObject("Clouds").transform;
            clouds.SetParent(life, false);
            for (int i = 0; i < 12; i++)
            {
                var mesh = SaveMesh(LowPolyFactory.Cloud(Seed + 700 + i));
                var go = Obj("Cloud", clouds, mesh, _lowPoly, new Vector3(R(rng, -240f, 240f), R(rng, 55f, 95f), R(rng, 90f, 260f)),
                    Quaternion.Euler(0, R(rng, -20, 20), 0), R(rng, 1f, 2f), false, false);
                var d = go.AddComponent<Drifter>();
                d.velocity = new Vector3(R(rng, 0.8f, 2f), 0, 0);
                d.minX = -260f; d.maxX = 260f;
            }

            // Chim
            var birds = new GameObject("Birds").AddComponent<BirdFlock>();
            birds.transform.SetParent(life, false);
            birds.birdMesh = SaveMesh(LowPolyFactory.Bird());
            birds.material = _lowPoly;

            // Bọt nước + cá nhảy
            var splash = MakeParticles("Splash", life, new Color(0.9f, 0.97f, 1f), 0.08f, 0.7f, 2.5f, 0, false);
            var spMain = splash.main;
            spMain.gravityModifier = 0.9f;
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
            var spShape = splash.shape;
            spShape.shapeType = ParticleSystemShapeType.Cone;
            spShape.angle = 25f;
            spShape.radius = 0.15f;
            splash.transform.rotation = Quaternion.Euler(-90, 0, 0);

            var jumper = new GameObject("FishJumper").AddComponent<FishJumper>();
            jumper.transform.SetParent(life, false);
            jumper.fishMesh = SaveMesh(LowPolyFactory.JumpFish());
            jumper.material = _lowPoly;
            jumper.splash = splash;

            // Khói ống khói (cả ngày lẫn đêm)
            foreach (var c in chimneys)
            {
                var smoke = MakeParticles("ChimneySmoke", life, new Color(0.93f, 0.93f, 0.93f), 0.45f, 4.5f, 0.7f, 2.5f, true);
                smoke.transform.position = c;
                smoke.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var sh = smoke.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 8f;
                sh.radius = 0.12f;
                var sol = smoke.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.4f));
                var rot = smoke.main;
                rot.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            }

            // Bọt + hơi nước chân thác
            var wb = LakeShape.WaterfallBase;
            var foam = MakeParticles("WaterfallFoam", life, new Color(0.95f, 0.99f, 1f), 0.22f, 1.1f, 2.6f, 30f, false);
            foam.transform.position = new Vector3(wb.x, 0.05f, wb.y);
            foam.transform.rotation = Quaternion.Euler(-90, 0, 0);
            var fMain = foam.main;
            fMain.gravityModifier = 0.7f;
            var fShape = foam.shape;
            fShape.shapeType = ParticleSystemShapeType.Cone;
            fShape.angle = 35f;
            fShape.radius = 1.3f;
            var mist = MakeParticles("WaterfallMist", life, new Color(1f, 1f, 1f, 0.6f), 1.1f, 2.6f, 0.5f, 5f, true);
            mist.transform.position = new Vector3(wb.x, 0.4f, wb.y);
            var mShape = mist.shape;
            mShape.shapeType = ParticleSystemShapeType.Sphere;
            mShape.radius = 1.6f;

            // Đom đóm (đêm) - vùng ven bờ gần người chơi
            var fireflies = MakeParticles("Fireflies", life, new Color(0.85f, 1f, 0.45f), 0.06f, 4f, 0.25f, 10, true);
            fireflies.transform.position = new Vector3(0, 1.5f, 14f);
            var ffShape = fireflies.shape;
            ffShape.shapeType = ParticleSystemShapeType.Box;
            ffShape.scale = new Vector3(40f, 3f, 22f);
            nightObjects.Add(fireflies.gameObject);

            // Phấn hoa / bụi nắng (ngày)
            var pollen = MakeParticles("Pollen", life, new Color(1f, 0.97f, 0.8f, 0.8f), 0.035f, 6f, 0.15f, 6, true);
            pollen.transform.position = new Vector3(0, 2.5f, 10f);
            var pShape = pollen.shape;
            pShape.shapeType = ParticleSystemShapeType.Box;
            pShape.scale = new Vector3(24f, 4f, 16f);
            dayObjects.Add(pollen.gameObject);
        }

        private static ParticleSystem MakeParticles(string name, Transform parent, Color color, float size, float lifetime, float speed, float rate, bool wander)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = color;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime * 1.3f);
            main.startSpeed = speed;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = rate;
            if (wander)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.6f;
                noise.frequency = 0.4f;
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                          new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
                col.color = g;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particle;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // =====================================================================
        // CAMERA + TAY + CẦN
        // =====================================================================
        private static Camera BuildCameraAndRig(out RodRig rig, out Bobber bobber, out FishingLineVisual line)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 600f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFovFit>(); // màn ngang: giữ góc nhìn ngang ~84° trên mọi tỉ lệ màn
            var camData = cam.GetUniversalAdditionalCameraData(); // lấy hoặc tự thêm
            camData.renderPostProcessing = true;
            camData.requiresDepthTexture = true;
            camGo.transform.SetPositionAndRotation(new Vector3(0, 2.05f, 0), Quaternion.Euler(7f, 0, 0));

            var handsRoot = new GameObject("HandsRoot").transform;
            handsRoot.SetParent(camGo.transform, false);

            var rodPivot = new GameObject("RodPivot").transform;
            rodPivot.SetParent(handsRoot, false);
            rodPivot.localPosition = new Vector3(0.3f, -0.2f, 0.55f); // màn ngang: tay ở góc phải dưới
            rodPivot.localRotation = Quaternion.Euler(55f, 0f, 0f);

            var rodMesh = SaveMesh(LowPolyFactory.Rod(out float rodLen));
            Obj("Rod", rodPivot, rodMesh, _lowPoly, Vector3.zero, Quaternion.identity, 1f, false, false).transform.localRotation = Quaternion.identity;
            ResetLocal(rodPivot.Find("Rod"));
            var tip = new GameObject("RodTip").transform;
            tip.SetParent(rodPivot, false);
            tip.localPosition = new Vector3(0, rodLen, 0);

            var handR = Obj("HandRight", rodPivot, SaveMesh(LowPolyFactory.Hand(true)), _lowPoly, Vector3.zero, Quaternion.identity, 1f, false, false).transform;
            handR.localPosition = new Vector3(0f, -0.05f, 0f);
            handR.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var handL = Obj("HandLeft", rodPivot, SaveMesh(LowPolyFactory.Hand(false)), _lowPoly, Vector3.zero, Quaternion.identity, 1f, false, false).transform;
            handL.localPosition = new Vector3(-0.07f, 0.1f, -0.05f);
            handL.localRotation = Quaternion.Euler(-90f, 0f, 20f);

            var sleeveMesh = SaveMesh(LowPolyFactory.Sleeve());
            AddSleeve("SleeveRight", rodPivot, sleeveMesh, handR, new Vector3(0.18f, -0.55f, -0.2f));
            AddSleeve("SleeveLeft", rodPivot, sleeveMesh, handL, new Vector3(-0.32f, -0.45f, -0.25f));

            rig = handsRoot.gameObject.AddComponent<RodRig>();
            rig.rodPivot = rodPivot;
            rig.rodTip = tip;

            var bobberGo = new GameObject("Bobber");
            bobberGo.AddComponent<MeshFilter>().sharedMesh = SaveMesh(LowPolyFactory.Bobber());
            var bmr = bobberGo.AddComponent<MeshRenderer>();
            bmr.sharedMaterial = _lowPoly;
            bmr.shadowCastingMode = ShadowCastingMode.Off;
            bobber = bobberGo.AddComponent<Bobber>();

            var lineGo = new GameObject("FishingLine");
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.widthMultiplier = 0.007f;
            lr.sharedMaterial = _particle;
            lr.startColor = lr.endColor = new Color(0.95f, 0.95f, 0.95f, 0.85f);
            lr.shadowCastingMode = ShadowCastingMode.Off;
            line = lineGo.AddComponent<FishingLineVisual>();
            line.rodTip = tip;
            line.bobber = bobberGo.transform;
            return cam;
        }

        private static void ResetLocal(Transform t)
        {
            if (!t) return;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }

        /// <summary>Ống tay áo nối từ ngoài khung hình (base, tọa độ local của rodPivot) tới bàn tay.</summary>
        private static void AddSleeve(string name, Transform parent, Mesh mesh, Transform hand, Vector3 basePos)
        {
            var go = Obj(name, parent, mesh, _lowPoly, Vector3.zero, Quaternion.identity, 1f, false, false).transform;
            var dir = hand.localPosition - basePos;
            go.localPosition = basePos;
            go.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            go.localScale = new Vector3(1f, dir.magnitude / 0.5f, 1f);
        }

        private static void BuildPostProcessing()
        {
            var path = ArtDir + "/PostProcess.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.5f);
            bloom.scatter.Override(0.65f);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(15f);
            color.contrast.Override(6f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);
            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.Neutral);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("PostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // =====================================================================
        // GIAO DIỆN (phong cách casual: khung kem viền tối, ván gỗ, nút nổi 3D, chữ viền)
        // =====================================================================
        private static void BuildUI(FishingController ctrl, UITheme th)
        {
            UIFactory.UseTheme(th);
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); // màn NGANG
            scaler.matchWidthOrHeight = 1f; // giữ theo chiều cao: máy dài (20:9) thì thêm chỗ hai bên
            var canvas = canvasGo.transform;

            var safe = UIFactory.Node("SafeArea", canvas).Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            var hud = canvasGo.AddComponent<FishingHUD>();
            hud.controller = ctrl;
            hud.theme = th;
            var shop = canvasGo.AddComponent<ShopPanel>();
            var lb = canvasGo.AddComponent<LeaderboardPanel>();
            var result = canvasGo.AddComponent<CatchResultPanel>();
            var dex = canvasGo.AddComponent<FishdexPanel>();

            BuildTopBar(safe, hud, th, shop);
            BuildCenterAndBottom(safe, hud, th);

            // 3 nút menu xếp dọc bên trái, dưới ô cấp độ (màn ngang: tay + cần ở bên phải, bảng kéo cá ở giữa dưới)
            var bShop = UIFactory.MakeButton(safe, "ShopButton", "CỬA HÀNG", th, th.accent, th.text, 34f, 1.6f);
            ((RectTransform)bShop.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -290), new Vector2(330, 108));
            var bDex = UIFactory.MakeButton(safe, "FishdexButton", "SỔ CÁ", th, th.success, th.text, 34f, 1.6f);
            ((RectTransform)bDex.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -416), new Vector2(330, 108));
            var bLb = UIFactory.MakeButton(safe, "LeaderboardButton", "XẾP HẠNG", th, th.teal, th.text, 34f, 1.6f);
            ((RectTransform)bLb.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -542), new Vector2(330, 108));
            UnityEventTools.AddPersistentListener(bShop.onClick, shop.Open);
            UnityEventTools.AddPersistentListener(bLb.onClick, lb.Open);
            UnityEventTools.AddPersistentListener(bDex.onClick, dex.Open);

            BuildCatchResult(canvas, result, ctrl, th);
            BuildShop(canvas, shop, th);
            BuildLeaderboard(canvas, lb, th);
            BuildFishdex(canvas, dex, th);
        }

        private static void BuildTopBar(Transform safe, FishingHUD hud, UITheme th, ShopPanel shop)
        {
            // --- Cấp độ: ô tối viền, huy hiệu tròn cam, thanh XP rãnh tối ---
            var lvl = UIFactory.Framed(safe, "LevelChip", th, th.chip, th.frameBorder, 5f, 2f);
            lvl.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -30), new Vector2(430, 124));
            var badge = UIFactory.Disc(lvl.transform, "Badge", th, th.accent, 6f);
            badge.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(124, 124));
            hud.levelText = UIFactory.Label(badge.transform, "Level", "1", 52, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true);
            hud.levelText.rectTransform.Stretch(0, 0, 0, 6);
            UIFactory.Label(lvl.transform, "Caption", "CẤP ĐỘ", 24, th.text, TextAlignmentOptions.Left, FontStyles.Bold, true)
                .rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(96, -12), new Vector2(320, 34));
            hud.xpBar = UIFactory.Bar(lvl.transform, "XP", th, th.track, th.teal);
            ((RectTransform)hud.xpBar.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -54), new Vector2(330, 48));
            hud.xpText = UIFactory.Label(hud.xpBar.transform, "XPText", "0/100", 24, th.text, TextAlignmentOptions.Right, FontStyles.Bold, true);
            hud.xpText.rectTransform.Stretch(12, 14, 0, 2);

            // --- Bãi câu + giờ ---
            var spot = UIFactory.Framed(safe, "SpotChip", th, th.chip, th.frameBorder, 5f, 2f);
            spot.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -168), new Vector2(430, 92));
            hud.spotText = UIFactory.Label(spot.transform, "Spot", "Hồ làng", 30, th.text, TextAlignmentOptions.Left, FontStyles.Bold, true);
            hud.spotText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -8), new Vector2(400, 42));
            hud.clockText = UIFactory.Label(spot.transform, "Clock", "16:30", 22, th.textDim, TextAlignmentOptions.Left);
            hud.clockText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -50), new Vector2(400, 32));

            // --- Xu (có nút "+" xanh lá mở cửa hàng) / số cá / đồng bộ ---
            Currency(safe, "CoinsChip", th, new Vector2(-28, -30), new Vector2(360, 84), th.accent, "xu", 40, out hud.coinsText, out _, true, shop);
            Currency(safe, "CatchChip", th, new Vector2(-28, -128), new Vector2(360, 74), th.teal, "cá", 34, out hud.catchesText, out _, false, null);
            Currency(safe, "SyncChip", th, new Vector2(-28, -214), new Vector2(360, 60), th.success, "", 24, out hud.syncText, out hud.syncDot, false, null, 30f);
        }

        /// <summary>Ô tiền tệ kiểu ảnh mẫu: viên tối viền, icon tròn chồng ra mép trái, số trắng viền, nút "+" tùy chọn.</summary>
        private static void Currency(Transform parent, string name, UITheme th, Vector2 pos, Vector2 size, Color iconColor, string iconText,
            float fontSize, out TMP_Text text, out Image icon, bool plus, ShopPanel shop, float iconSize = 0f)
        {
            var bg = UIFactory.Framed(parent, name, th, th.chip, th.frameBorder, 5f, 2.4f);
            bg.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), pos, size);
            float isz = iconSize > 0 ? iconSize : size.y + 10f;
            var disc = UIFactory.Disc(bg.transform, "Icon", th, iconColor, iconSize > 0 ? 4f : 5f);
            disc.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(iconSize > 0 ? 34 : 6, 0), new Vector2(isz, isz));
            icon = UIFactory.FillOf(disc);
            if (!string.IsNullOrEmpty(iconText))
                UIFactory.Label(disc.transform, "T", iconText, isz * 0.34f, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true).rectTransform.Stretch(0, 0, 0, 4);
            float rightPad = 22f;
            if (plus)
            {
                var b = UIFactory.MakeButton(bg.transform, "Plus", "+", th, th.success, th.text, 48f, 1.2f);
                ((RectTransform)b.transform).Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 2), new Vector2(size.y - 6, size.y - 6));
                if (shop) UnityEventTools.AddPersistentListener(b.onClick, shop.Open);
                rightPad = size.y + 6;
            }
            text = UIFactory.Label(bg.transform, "Value", "0", fontSize, th.text, TextAlignmentOptions.Right, FontStyles.Bold, true);
            text.rectTransform.Stretch(isz * 0.5f + 20, rightPad, 0, 4);
        }

        private static void BuildCenterAndBottom(Transform safe, FishingHUD hud, UITheme th)
        {
            // Cảnh báo cá cắn: đĩa cam viền dày + dấu "!" trắng viền
            var bite = UIFactory.Disc(safe, "BiteAlert", th, th.accent, 9f);
            bite.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(180, 180));
            UIFactory.Label(bite.transform, "Mark", "!", 136, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true).rectTransform.Stretch(0, 0, 0, 8);
            hud.biteAlert = bite.rectTransform;

            // Gợi ý thao tác: viên tối viền, chữ trắng viền
            var hint = UIFactory.Framed(safe, "Hint", th, th.chip, th.frameBorder, 5f, 3f);
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 440), new Vector2(860, 90));
            hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hud.hintGroup.blocksRaycasts = false;
            hud.hintText = UIFactory.Label(hint.transform, "Text", "Vuốt lên để quăng cần", 34, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true);
            hud.hintText.rectTransform.Stretch(24, 24, 0, 4);

            // Thông báo nổi: khung kem viền tối
            var toast = UIFactory.Framed(safe, "Toast", th, th.panel, th.frameBorder, 7f, 1.6f, false, 4f);
            toast.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(760, 90));
            hud.toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            hud.toastGroup.blocksRaycasts = false;
            hud.toastText = UIFactory.Label(toast.transform, "Text", "", 30, th.textDark, TextAlignmentOptions.Center, FontStyles.Bold);
            hud.toastText.rectTransform.Stretch(28, 28, 0, 0);

            // Bảng kéo cá: khung kem viền tối + viền trong nhạt
            var fight = UIFactory.Framed(safe, "FightPanel", th, th.panel, th.frameBorder, 9f, 1.3f, false, 5f);
            fight.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(990, 310));
            hud.fightGroup = fight.gameObject.AddComponent<CanvasGroup>();
            hud.fightGroup.blocksRaycasts = false;
            hud.tensionLabel = UIFactory.Label(fight.transform, "TensionLabel", "LỰC CĂNG", 30, th.textDark, TextAlignmentOptions.Left, FontStyles.Bold);
            hud.tensionLabel.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -26), new Vector2(470, 46));
            hud.runningText = UIFactory.Label(fight.transform, "Running", "CÁ ĐANG VÙNG!", 28, th.danger, TextAlignmentOptions.Right, FontStyles.Bold, true);
            hud.runningText.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -26), new Vector2(440, 46));

            // Rãnh lực căng: viền tối, 3 vùng xanh / vàng / đỏ, kim trắng viền
            var trackOuter = UIFactory.Box(fight.transform, "TensionTrack", th.rounded, th.frameBorder, 1.6f);
            trackOuter.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -86), new Vector2(910, 54));
            var track = UIFactory.Node("Zones", trackOuter.transform).Stretch(5, 5, 5, 5);
            Zone(track, th, 0f, 0.6f, th.success);
            Zone(track, th, 0.6f, 0.85f, th.warning);
            Zone(track, th, 0.85f, 1f, th.danger);
            var needle = UIFactory.Framed(track, "Needle", th, Color.white, th.frameBorder, 4f, 0.5f);
            needle.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 80));
            hud.tensionTrack = track;
            hud.tensionNeedle = needle.rectTransform;

            UIFactory.Label(fight.transform, "DistLabel", "KÉO CÁ VÀO BỜ", 26, th.textDarkDim, TextAlignmentOptions.Left, FontStyles.Bold)
                .rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -164), new Vector2(560, 40));
            hud.distanceBar = UIFactory.Bar(fight.transform, "Distance", th, th.track, th.teal);
            ((RectTransform)hud.distanceBar.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -222), new Vector2(910, 44));
            var marker = UIFactory.Disc(hud.distanceBar.transform, "FishMarker", th, th.accent, 5f);
            marker.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70));
            UIFactory.Label(marker.transform, "T", "CÁ", 22, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true).rectTransform.Stretch(0, 0, 0, 3);
            hud.fishMarker = marker.rectTransform;

            // Dải "HOÀN HẢO" xanh lá viền tối, nằm ngay trên bảng kéo cá
            var perfect = UIFactory.Framed(fight.transform, "PerfectChip", th, th.success, th.frameBorder, 5f, 3f);
            perfect.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(320, 70));
            UIFactory.Label(perfect.transform, "T", "HOÀN HẢO", 32, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true).rectTransform.Stretch(0, 0, 0, 4);
            hud.perfectChip = perfect.gameObject.AddComponent<CanvasGroup>();
            hud.perfectChip.blocksRaycasts = false;
        }

        private static void Zone(RectTransform track, UITheme th, float from, float to, Color c)
        {
            var z = UIFactory.Box(track, "Zone", th.rounded, c, 1.2f);
            z.rectTransform.anchorMin = new Vector2(from, 0);
            z.rectTransform.anchorMax = new Vector2(to, 1);
            z.rectTransform.offsetMin = new Vector2(2, 0);
            z.rectTransform.offsetMax = new Vector2(-2, 0);
            var shine = UIFactory.Box(z.transform, "Shine", th.rounded, new Color(1, 1, 1, 0.22f), 0.8f);
            shine.rectTransform.anchorMin = new Vector2(0, 0.55f);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.offsetMin = new Vector2(3, 0);
            shine.rectTransform.offsetMax = new Vector2(-3, -2);
        }

        /// <summary>Lớp phủ tối + cửa sổ khung kem viền dày + ván gỗ tiêu đề + nút đóng ở góc.</summary>
        private static (CanvasGroup root, RectTransform window) Overlay(Transform canvas, string name, UITheme th, Vector2 windowSize,
            string title, float plankWidth = 520f)
        {
            var bg = UIFactory.Box(canvas, name, null, th.backdrop, 1f, true);
            bg.rectTransform.Stretch();
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            var win = UIFactory.Framed(bg.transform, "Window", th, th.panel, th.frameBorder, 11f, 1.3f, true, 6f);
            win.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), windowSize);
            if (!string.IsNullOrEmpty(title))
            {
                var plank = UIFactory.Plank(win.transform, "TitlePlank", title, th, 48f, 2f);
                plank.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(26, -8), new Vector2(plankWidth, 104));
            }
            return (cg, win.rectTransform);
        }

        private static void BuildCatchResult(Transform canvas, CatchResultPanel p, FishingController ctrl, UITheme th)
        {
            var (root, card) = Overlay(canvas, "CatchResult", th, new Vector2(1320, 760), null);
            // Màn ngang: cột trái = thông tin cá, cột phải = thưởng + nút câu tiếp
            const float LeftX = -250f, RightX = 380f;
            p.controller = ctrl;
            p.theme = th;
            p.root = root;
            p.card = card;

            // Ván gỗ đổi màu theo độ hiếm
            var plank = UIFactory.Plank(card, "RarityPlank", "THƯỜNG", th, 40f, -1.5f);
            plank.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(560, 104));
            p.banner = UIFactory.FillOf(plank);
            p.rarityText = plank.GetComponentInChildren<TMP_Text>();

            TMP_Text L(string n, string txt, float size, Color c, float y, float h, FontStyles st = FontStyles.Normal, bool outline = false)
            {
                var t = UIFactory.Label(card, n, txt, size, c, TextAlignmentOptions.Center, st, outline);
                t.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(LeftX, y), new Vector2(720, h));
                return t;
            }
            L("Caption", "BẠN ĐÃ CÂU ĐƯỢC", 26, th.textDarkDim, -86, 40, FontStyles.Bold);
            p.nameText = L("Name", "Cá chép", 70, th.textDark, -124, 92, FontStyles.Bold);
            p.starsText = L("Stars", "●", 42, th.textDark, -214, 56);
            p.weightText = L("Weight", "0.00 kg", 116, th.accent, -270, 146, FontStyles.Bold, true);
            p.lengthText = L("Length", "Dài 0 cm", 30, th.textDarkDim, -420, 44, FontStyles.Bold);
            p.qualityText = L("Quality", "", 32, th.text, -466, 46, FontStyles.Bold, true);
            p.badgesText = L("Badges", "", 30, th.text, -520, 52, FontStyles.Bold, true);

            var xpChip = UIFactory.Framed(card, "XPChip", th, th.chip, th.frameBorder, 5f, 2f);
            xpChip.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(RightX, -150), new Vector2(420, 108));
            p.xpText = UIFactory.Label(xpChip.transform, "T", "+0 XP", 40, th.teal, TextAlignmentOptions.Center, FontStyles.Bold, true);
            p.xpText.rectTransform.Stretch(0, 0, 0, 4);
            var coinChip = UIFactory.Framed(card, "CoinChip", th, th.chip, th.frameBorder, 5f, 2f);
            coinChip.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(RightX, -290), new Vector2(420, 108));
            p.coinsText = UIFactory.Label(coinChip.transform, "T", "+0 xu", 40, th.accent, TextAlignmentOptions.Center, FontStyles.Bold, true);
            p.coinsText.rectTransform.Stretch(0, 0, 0, 4);

            p.continueButton = UIFactory.MakeButton(card, "Continue", "CÂU TIẾP", th, th.accent, th.text, 46f, 1.6f);
            ((RectTransform)p.continueButton.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(RightX, 60), new Vector2(460, 140));
            root.gameObject.SetActive(false);
        }

        private static RectTransform ScrollList(RectTransform window, float top, float bottom, out ScrollRect sr)
        {
            var view = UIFactory.Node("Scroll", window).Stretch(34, 34, top, bottom);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); // để nhận thao tác cuộn
            hit.color = new Color(0, 0, 0, 0.001f);
            sr = view.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30f;

            var content = UIFactory.Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16;
            vlg.padding = new RectOffset(0, 0, 6, 24);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;
            sr.viewport = view;
            return content;
        }

        private static Button[] Tabs(RectTransform window, UITheme th, string[] labels, float y)
        {
            var arr = new Button[labels.Length];
            float total = window.sizeDelta.x - 72f, gap = 14f, w = (total - gap * (labels.Length - 1)) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                arr[i] = UIFactory.MakeButton(window, "Tab" + i, labels[i], th, th.tabOff, th.text, 30f, 1.4f);
                ((RectTransform)arr[i].transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(36 + i * (w + gap), y), new Vector2(w, 96));
            }
            return arr;
        }

        private static void BuildShop(Transform canvas, ShopPanel p, UITheme th)
        {
            var (root, win) = Overlay(canvas, "Shop", th, new Vector2(1400, 900), "Cửa hàng", 460f);
            p.theme = th; p.root = root; p.window = win;
            p.coinsText = UIFactory.Label(win, "Coins", "", 32, th.accent, TextAlignmentOptions.Left, FontStyles.Bold, true);
            p.coinsText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -84), new Vector2(880, 48));
            var close = UIFactory.CloseButton(win, th);
            UnityEventTools.AddPersistentListener(close.onClick, p.Close);
            p.tabButtons = Tabs(win, th, new[] { "Bãi câu", "Cần", "Dây", "Mồi" }, -146);
            p.listContent = ScrollList(win, 262, 120, out p.scroll);
            p.messageText = UIFactory.Label(win, "Message", "", 32, th.accent, TextAlignmentOptions.Center, FontStyles.Bold, true);
            p.messageText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(920, 60));
            root.gameObject.SetActive(false);
        }

        private static void BuildLeaderboard(Transform canvas, LeaderboardPanel p, UITheme th)
        {
            var (root, win) = Overlay(canvas, "Leaderboard", th, new Vector2(1400, 900), "Xếp hạng", 460f);
            p.theme = th; p.root = root; p.window = win;
            var close = UIFactory.CloseButton(win, th);
            UnityEventTools.AddPersistentListener(close.onClick, p.Close);
            p.tabButtons = Tabs(win, th, new[] { "Tổng số cá", "Cá to nhất", "Tuần này" }, -86);
            p.statusText = UIFactory.Label(win, "Status", "", 28, th.textDarkDim, TextAlignmentOptions.Center, FontStyles.Bold);
            p.statusText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(1300, 90));
            p.listContent = ScrollList(win, 300, 156, out _);
            var me = UIFactory.Framed(win, "MyRank", th, th.chip, th.frameBorder, 5f, 2f);
            me.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(1330, 104));
            p.myRankText = UIFactory.Label(me.transform, "T", "", 30, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true);
            p.myRankText.rectTransform.Stretch(20, 20, 0, 4);
            root.gameObject.SetActive(false);
        }

        private static void BuildFishdex(Transform canvas, FishdexPanel p, UITheme th)
        {
            var (root, win) = Overlay(canvas, "Fishdex", th, new Vector2(1400, 900), "Sổ tay cá", 460f);
            p.theme = th; p.root = root; p.window = win;
            var close = UIFactory.CloseButton(win, th);
            UnityEventTools.AddPersistentListener(close.onClick, p.Close);
            p.progressText = UIFactory.Label(win, "Progress", "", 32, th.textDark, TextAlignmentOptions.Left, FontStyles.Bold);
            p.progressText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -86), new Vector2(600, 46));
            p.progressBar = UIFactory.Bar(win, "ProgressBar", th, th.track, th.accent);
            ((RectTransform)p.progressBar.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -140), new Vector2(1320, 46));
            p.listContent = ScrollList(win, 210, 40, out _);
            root.gameObject.SetActive(false);
        }

        // =====================================================================
        private static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        private static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
