#if UNITY_EDITOR
using System.IO;
using FishingPOV.Data;
using FishingPOV.Online;
using UnityEditor;
using UnityEngine;

namespace FishingPOV.EditorTools
{
    /// <summary>
    /// Menu "FishingPOV/1. Tạo dữ liệu mẫu": sinh sẵn loài cá, bãi câu, vật phẩm, GameDatabase, BackendConfig.
    /// Số liệu ở đây khớp với backend/functions/src/game_data.json.
    /// Chạy lại sẽ GHI ĐÈ các asset cùng tên (chỉ trong thư mục Data/Sample).
    /// </summary>
    public static class SampleContentCreator
    {
        public const string Root = "Assets/_Project/Data";
        private const string Sample = Root + "/Sample";

        [MenuItem("FishingPOV/1. Tạo dữ liệu mẫu", priority = 1)]
        public static void Create()
        {
            Directory.CreateDirectory(Sample + "/Fish");
            Directory.CreateDirectory(Sample + "/Spots");
            Directory.CreateDirectory(Sample + "/Gear");
            AssetDatabase.Refresh();

            // ===== Loài cá =====
            var carp      = Fish("carp", "Cá chép", Rarity.Common, 0.5f, 15f, 2.5f, 1.5f, 4.6f, TimeOfDayMask.All, new[] { "bait_corn", "bait_bread" }, 1.0f, 1.0f, 0.25f, 10, 5, FishBehavior.Smooth);
            var tilapia   = Fish("tilapia", "Cá rô phi", Rarity.Common, 0.2f, 3f, 0.8f, 0.4f, 4.4f, TimeOfDayMask.All, new string[0], 0.7f, 0.8f, 0.35f, 8, 3, FishBehavior.Mixed);
            var catfish   = Fish("catfish", "Cá trê", Rarity.Uncommon, 0.5f, 10f, 2f, 1.2f, 4.9f, TimeOfDayMask.Dusk | TimeOfDayMask.Night, new[] { "bait_worm", "bait_shrimp" }, 1.3f, 1.2f, 0.3f, 18, 10, FishBehavior.Sinker);
            var snakehead = Fish("snakehead", "Cá lóc", Rarity.Uncommon, 0.5f, 8f, 1.8f, 1.0f, 5.2f, TimeOfDayMask.All, new[] { "bait_worm", "bait_shrimp" }, 1.4f, 1.0f, 0.55f, 20, 12, FishBehavior.Dart);
            var goldKoi   = Fish("gold_carp", "Cá chép vàng", Rarity.Rare, 1f, 20f, 4f, 2.5f, 4.6f, TimeOfDayMask.Dawn | TimeOfDayMask.Dusk, new[] { "bait_corn" }, 1.5f, 1.4f, 0.3f, 50, 40, FishBehavior.Floater);
            var pangasius = Fish("pangasius", "Cá tra", Rarity.Common, 1f, 30f, 4f, 3f, 4.8f, TimeOfDayMask.All, new string[0], 1.5f, 1.3f, 0.3f, 15, 8, FishBehavior.Sinker);
            var bigSnake  = Fish("giant_snakehead", "Cá lóc bông", Rarity.Rare, 1f, 15f, 4f, 2.5f, 5.2f, TimeOfDayMask.All, new[] { "bait_shrimp" }, 2.0f, 1.4f, 0.6f, 60, 45, FishBehavior.Dart);
            var giantCat  = Fish("giant_catfish", "Cá tra dầu", Rarity.Legendary, 20f, 250f, 60f, 35f, 4.8f, TimeOfDayMask.Night, new[] { "bait_shrimp" }, 3.5f, 3.0f, 0.4f, 400, 300, FishBehavior.Sinker);

            // ===== Vật phẩm =====
            var rodBamboo = Rod("rod_bamboo", "Cần tre", 1, 0, 1, 0, 1.0f, 1.0f, 0.15f, 0f);
            var rodCarbon = Rod("rod_carbon", "Cần carbon", 2, 600, 3, 15, 1.25f, 1.3f, 0.3f, 0.2f);
            var rodPro    = Rod("rod_pro", "Cần Pro X", 3, 3000, 8, 120, 1.5f, 1.7f, 0.45f, 0.5f);
            var lineBasic = Line("line_basic", "Dây cước", 1, 0, 1, 0, 1.0f);
            var lineBraid = Line("line_braid", "Dây dù bện", 2, 450, 2, 10, 1.5f);
            var lineSteel = Line("line_titan", "Dây titan", 3, 2500, 7, 80, 2.4f);
            var baitBread = Bait("bait_bread", "Bánh mì", 1, 0, 1, 0, 1.0f, 0f);
            var baitWorm  = Bait("bait_worm", "Giun đất", 1, 120, 2, 5, 0.9f, 0.2f);
            var baitCorn  = Bait("bait_corn", "Bắp ngọt", 2, 250, 3, 15, 0.85f, 0.4f);
            var baitShrimp= Bait("bait_shrimp", "Tôm sống", 3, 900, 5, 40, 0.8f, 1.0f);

            // ===== Bãi câu =====
            var lake = Spot("lake", "Hồ làng", "Fishing_Lake", 1, 0, 0, 22f, new Vector2(3f, 10f),
                (carp, 40), (tilapia, 50), (catfish, 15), (snakehead, 15), (goldKoi, 3));
            var river = Spot("river", "Sông Mê Kông", "Fishing_River", 4, 30, 1500, 30f, new Vector2(4f, 12f),
                (pangasius, 50), (tilapia, 20), (catfish, 20), (bigSnake, 6), (giantCat, 0.6f));

            // ===== Database =====
            var db = LoadOrCreate<GameDatabase>(Root + "/GameDatabase.asset");
            db.species = new System.Collections.Generic.List<FishSpecies> { carp, tilapia, catfish, snakehead, goldKoi, pangasius, bigSnake, giantCat };
            db.spots = new System.Collections.Generic.List<FishingSpot> { lake, river };
            db.rods = new System.Collections.Generic.List<RodData> { rodBamboo, rodCarbon, rodPro };
            db.lines = new System.Collections.Generic.List<LineData> { lineBasic, lineBraid, lineSteel };
            db.baits = new System.Collections.Generic.List<BaitData> { baitBread, baitWorm, baitCorn, baitShrimp };
            db.starterRod = rodBamboo; db.starterLine = lineBasic; db.starterBait = baitBread; db.starterSpot = lake;
            EditorUtility.SetDirty(db);

            LoadOrCreate<BackendConfig>(Root + "/BackendConfig.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = db;
            Debug.Log("[FishingPOV] Đã tạo dữ liệu mẫu tại " + Root);
        }

        // ===== Helpers =====
        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static FishSpecies Fish(string id, string name, Rarity r, float min, float max, float mean, float sd, float lenK,
            TimeOfDayMask time, string[] baits, float strength, float stamina, float erratic, int xp, int coins,
            FishBehavior behavior = FishBehavior.Mixed)
        {
            var f = LoadOrCreate<FishSpecies>($"{Sample}/Fish/Fish_{id}.asset");
            f.id = id; f.displayName = name; f.rarity = r;
            f.minWeightKg = min; f.maxWeightKg = max; f.meanWeightKg = mean; f.stdDevKg = sd; f.lengthFactor = lenK;
            f.activeTime = time; f.preferredBaitIds = baits;
            f.strength = strength; f.stamina = stamina; f.erratic = erratic;
            f.xpReward = xp; f.coinReward = coins;
            f.behavior = behavior;
            EditorUtility.SetDirty(f);
            return f;
        }

        private static void Base(GearItem g, string id, string name, int tier, int price, int lv, int catches)
        {
            g.id = id; g.displayName = name; g.tier = tier; g.price = price; g.unlockLevel = lv; g.unlockTotalCatches = catches;
            EditorUtility.SetDirty(g);
        }

        private static RodData Rod(string id, string name, int tier, int price, int lv, int catches, float cast, float power, float flex, float luck)
        {
            var g = LoadOrCreate<RodData>($"{Sample}/Gear/{id}.asset");
            Base(g, id, name, tier, price, lv, catches);
            g.castDistanceMul = cast; g.reelPower = power; g.flexAbsorb = flex; g.sizeLuck = luck;
            return g;
        }

        private static LineData Line(string id, string name, int tier, int price, int lv, int catches, float strength)
        {
            var g = LoadOrCreate<LineData>($"{Sample}/Gear/{id}.asset");
            Base(g, id, name, tier, price, lv, catches);
            g.breakStrength = strength;
            return g;
        }

        private static BaitData Bait(string id, string name, int tier, int price, int lv, int catches, float biteMul, float rarity)
        {
            var g = LoadOrCreate<BaitData>($"{Sample}/Gear/{id}.asset");
            Base(g, id, name, tier, price, lv, catches);
            g.biteTimeMul = biteMul; g.rarityBonus = rarity;
            return g;
        }

        private static FishingSpot Spot(string id, string name, string scene, int lv, int catches, int price, float maxCast, Vector2 wait,
            params (FishSpecies sp, float w)[] fish)
        {
            var s = LoadOrCreate<FishingSpot>($"{Sample}/Spots/Spot_{id}.asset");
            s.id = id; s.displayName = name; s.sceneName = scene;
            s.unlockLevel = lv; s.unlockTotalCatches = catches; s.unlockPrice = price;
            s.maxCastDistance = maxCast; s.biteWaitRange = wait;
            s.fish.Clear();
            foreach (var (sp, w) in fish) s.fish.Add(new SpotFishEntry { species = sp, weight = w });
            EditorUtility.SetDirty(s);
            return s;
        }
    }
}
#endif
