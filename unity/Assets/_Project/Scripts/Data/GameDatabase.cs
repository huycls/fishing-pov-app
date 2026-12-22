using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FishingPOV.Data
{
    /// <summary>
    /// Kho dữ liệu trung tâm: tất cả loài cá, bãi câu, vật phẩm.
    /// Tạo 1 asset duy nhất và gán vào GameBootstrap.
    /// </summary>
    [CreateAssetMenu(menuName = "FishingPOV/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public List<FishSpecies> species = new List<FishSpecies>();
        public List<FishingSpot> spots = new List<FishingSpot>();
        public List<RodData> rods = new List<RodData>();
        public List<LineData> lines = new List<LineData>();
        public List<BaitData> baits = new List<BaitData>();

        [Header("Đồ mặc định khi tạo nhân vật mới")]
        public RodData starterRod;
        public LineData starterLine;
        public BaitData starterBait;
        public FishingSpot starterSpot;

        private Dictionary<string, FishSpecies> _species;
        private Dictionary<string, FishingSpot> _spots;
        private Dictionary<string, GearItem> _gear;

        public void BuildLookups()
        {
            _species = species.Where(s => s != null).ToDictionary(s => s.id);
            _spots = spots.Where(s => s != null).ToDictionary(s => s.id);
            _gear = new Dictionary<string, GearItem>();
            foreach (var g in AllGear()) _gear[g.id] = g;
        }

        public IEnumerable<GearItem> AllGear()
        {
            foreach (var r in rods) if (r != null) yield return r;
            foreach (var l in lines) if (l != null) yield return l;
            foreach (var b in baits) if (b != null) yield return b;
        }

        public FishSpecies GetSpecies(string id) { if (_species == null) BuildLookups(); return id != null && _species.TryGetValue(id, out var v) ? v : null; }
        public FishingSpot GetSpot(string id) { if (_spots == null) BuildLookups(); return id != null && _spots.TryGetValue(id, out var v) ? v : null; }
        public GearItem GetGear(string id) { if (_gear == null) BuildLookups(); return id != null && _gear.TryGetValue(id, out var v) ? v : null; }
        public T GetGear<T>(string id) where T : GearItem => GetGear(id) as T;
    }
}
