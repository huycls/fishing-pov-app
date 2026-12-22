using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>Bật/tắt object theo ngày/đêm: đèn nhà sàn, đom đóm (đêm), phấn hoa, chim (ngày).</summary>
    public class DayNightToggle : MonoBehaviour
    {
        public GameObject[] dayOnly;
        public GameObject[] nightOnly;

        private bool? _last;

        private void Update()
        {
            var dnc = DayNightCycle.Instance;
            if (dnc == null) return;
            bool night = dnc.IsNight;
            if (_last == night) return;
            _last = night;
            if (dayOnly != null) foreach (var g in dayOnly) if (g) g.SetActive(!night);
            if (nightOnly != null) foreach (var g in nightOnly) if (g) g.SetActive(night);
        }
    }
}
