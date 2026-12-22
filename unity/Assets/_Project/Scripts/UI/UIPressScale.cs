using UnityEngine;
using UnityEngine.EventSystems;

namespace FishingPOV.UI
{
    /// <summary>Hiệu ứng lún nhẹ khi bấm nút.</summary>
    public class UIPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressed = 0.93f;
        private float _target = 1f;

        public void OnPointerDown(PointerEventData e) => _target = pressed;
        public void OnPointerUp(PointerEventData e) => _target = 1f;
        public void OnPointerExit(PointerEventData e) => _target = 1f;

        private void OnDisable() { _target = 1f; transform.localScale = Vector3.one; }

        private void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, _target, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
