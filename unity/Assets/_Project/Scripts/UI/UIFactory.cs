using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FishingPOV.UI
{
    /// <summary>
    /// Hàm dựng UI bằng code, dùng chung cho SceneBuilder (lúc dựng scene) và các panel (sinh dòng lúc chạy).
    /// Phong cách: khung viền tối dày, nút nổi 3D, ván gỗ tiêu đề, chữ trắng viền nâu.
    /// Gọi UseTheme(theme) trước khi dựng để có font + chữ viền.
    /// </summary>
    public static class UIFactory
    {
        public static UITheme Theme { get; private set; }

        public static void UseTheme(UITheme th) => Theme = th;

        // ================= Cơ bản =================
        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Khối nền bo góc một màu. radius = hệ số bo (1 = mặc định, 2 = tròn hơn, 0.5 = vuông hơn).</summary>
        public static Image Box(Transform parent, string name, Sprite sprite, Color color, float radius = 1f, bool raycast = false)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, radius);
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>
        /// Chữ. outline = true -> chữ dùng material viền nâu + bóng đổ (cho chữ trắng trên nút / nền tối / ván gỗ).
        /// </summary>
        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, bool outline = false)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Theme != null && Theme.font != null) t.font = Theme.font;
            if (outline && Theme != null && Theme.outlineMaterial != null) t.fontSharedMaterial = Theme.outlineMaterial;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.richText = true;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        // ================= Khung có viền =================
        /// <summary>
        /// Khung bo góc có viền: lớp ngoài màu viền, lớp trong màu nền (thụt vào `border` px).
        /// rim > 0: thêm 1 viền trong nhạt (kiểu khung giấy da trong ảnh mẫu).
        /// Trả về lớp NGOÀI; nội dung đặt làm con của lớp ngoài (vẽ đè lên nền).
        /// </summary>
        public static Image Framed(Transform parent, string name, UITheme th, Color fill, Color border, float borderPx = 6f,
            float radius = 1f, bool raycast = false, float rim = 0f, Color? rimColor = null)
        {
            var outer = Box(parent, name, th.rounded, border, radius, raycast);
            float innerRadius = radius * 0.8f;
            if (rim > 0f)
            {
                var r = Box(outer.transform, "Rim", th.rounded, rimColor ?? th.frameRim, innerRadius);
                r.rectTransform.Stretch(borderPx, borderPx, borderPx, borderPx);
                var f = Box(r.transform, "Fill", th.rounded, fill, innerRadius * 0.85f);
                f.rectTransform.Stretch(rim, rim, rim, rim);
            }
            else
            {
                var f = Box(outer.transform, "Fill", th.rounded, fill, innerRadius);
                f.rectTransform.Stretch(borderPx, borderPx, borderPx, borderPx);
            }
            return outer;
        }

        /// <summary>Lấy Image lớp nền của khung (để đổi màu lúc chạy).</summary>
        public static Image FillOf(Image framed)
        {
            var t = framed.transform.Find("Fill") ?? framed.transform.Find("Rim/Fill");
            return t ? t.GetComponent<Image>() : framed;
        }

        /// <summary>Hình tròn có viền (huy hiệu cấp, đồng xu, hạng).</summary>
        public static Image Disc(Transform parent, string name, UITheme th, Color fill, float borderPx = 5f, Color? border = null)
        {
            var outer = Box(parent, name, th.circle, border ?? th.frameBorder);
            var inner = Box(outer.transform, "Fill", th.circle, fill);
            inner.rectTransform.Stretch(borderPx, borderPx, borderPx, borderPx);
            var shine = Box(inner.transform, "Shine", th.circle, new Color(1, 1, 1, 0.22f));
            shine.rectTransform.anchorMin = new Vector2(0.18f, 0.5f);
            shine.rectTransform.anchorMax = new Vector2(0.82f, 0.92f);
            shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
            return outer;
        }

        // ================= Nút nổi 3D =================
        /// <summary>
        /// Nút nổi: viền tối -> gờ dưới (màu tối hơn) -> mặt nút -> vệt bóng nửa trên -> chữ trắng viền.
        /// targetGraphic là MẶT nút (đổi màu được qua ((Image)btn.targetGraphic).color).
        /// </summary>
        public static Button MakeButton(Transform parent, string name, string label, UITheme th, Color face, Color fg,
            float fontSize = 34f, float radius = 1.4f)
        {
            const float border = 4f, lip = 7f;
            var outer = Box(parent, name, th.rounded, th.frameBorder, radius, true);
            var lipImg = Box(outer.transform, "Lip", th.rounded, UITheme.Lip(face), radius * 0.85f);
            lipImg.rectTransform.Stretch(border, border, border, border);
            var faceImg = Box(outer.transform, "Face", th.rounded, face, radius * 0.85f);
            faceImg.rectTransform.Stretch(border, border, border, border + lip);
            var shine = Box(faceImg.transform, "Shine", th.rounded, new Color(1, 1, 1, 0.2f), radius * 0.7f);
            shine.rectTransform.anchorMin = new Vector2(0, 0.52f);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.offsetMin = new Vector2(6, 0);
            shine.rectTransform.offsetMax = new Vector2(-6, -4);

            var btn = outer.gameObject.AddComponent<Button>();
            btn.targetGraphic = faceImg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.75f);
            btn.colors = cb;
            outer.gameObject.AddComponent<UIPressScale>();

            var t = Label(faceImg.transform, "Label", label, fontSize, fg, TextAlignmentOptions.Center, FontStyles.Bold, true);
            t.rectTransform.Stretch(10, 10, 2, 2);
            return btn;
        }

        /// <summary>Đổi màu mặt + gờ của nút nổi (dùng cho tab đang chọn / không chọn).</summary>
        public static void SetButtonColor(Button b, Color face, Color labelColor)
        {
            if (!b) return;
            if (b.targetGraphic is Image f) f.color = face;
            var lipT = b.transform.Find("Lip");
            if (lipT) lipT.GetComponent<Image>().color = UITheme.Lip(face);
            var lbl = b.GetComponentInChildren<TMP_Text>();
            if (lbl) lbl.color = labelColor;
        }

        /// <summary>Nút đóng "×" xám đậm, đặt chồng lên góc trên phải cửa sổ.</summary>
        public static Button CloseButton(RectTransform window, UITheme th)
        {
            var b = MakeButton(window, "Close", "×", th, th.neutral, th.text, 64f, 1.2f);
            ((RectTransform)b.transform).Place(new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-14, -14), new Vector2(104, 104));
            return b;
        }

        // ================= Ván gỗ tiêu đề =================
        /// <summary>Tấm ván gỗ có viền tối, gân sáng phía trên, chữ trắng viền; nghiêng `tilt` độ.</summary>
        public static Image Plank(Transform parent, string name, string title, UITheme th, float fontSize = 46f, float tilt = 2f)
        {
            var outer = Box(parent, name, th.rounded, th.frameBorder, 0.6f);
            var body = Box(outer.transform, "Fill", th.rounded, th.plank, 0.5f);
            body.rectTransform.Stretch(5, 5, 5, 5);
            var hi = Box(body.transform, "Grain", th.rounded, new Color(1f, 1f, 1f, 0.2f), 0.4f); // trong suốt -> đổi màu ván vẫn đẹp
            hi.rectTransform.anchorMin = new Vector2(0, 0.62f);
            hi.rectTransform.anchorMax = Vector2.one;
            hi.rectTransform.offsetMin = new Vector2(4, 0);
            hi.rectTransform.offsetMax = new Vector2(-4, -4);
            var lo = Box(body.transform, "Shade", th.rounded, new Color(0f, 0f, 0f, 0.22f), 0.4f);
            lo.rectTransform.anchorMin = Vector2.zero;
            lo.rectTransform.anchorMax = new Vector2(1, 0.16f);
            lo.rectTransform.offsetMin = new Vector2(4, 3);
            lo.rectTransform.offsetMax = new Vector2(-4, 0);
            var t = Label(body.transform, "Title", title, fontSize, th.text, TextAlignmentOptions.Center, FontStyles.Bold, true);
            t.rectTransform.Stretch(18, 18, 0, 4);
            outer.rectTransform.localRotation = Quaternion.Euler(0, 0, tilt);
            return outer;
        }

        // ================= Thanh tiến độ =================
        /// <summary>Thanh tiến độ: viền tối, rãnh xám nâu, ruột màu có vệt bóng.</summary>
        public static UIBar Bar(Transform parent, string name, UITheme th, Color trackColor, Color fill, float radius = 2f)
        {
            var outer = Box(parent, name, th.rounded, th.frameBorder, radius);
            var track = Box(outer.transform, "Track", th.rounded, trackColor, radius * 0.85f);
            track.rectTransform.Stretch(4, 4, 4, 4);
            var f = Box(track.transform, "Fill", th.rounded, fill, radius * 0.85f);
            f.rectTransform.anchorMin = Vector2.zero;
            f.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            f.rectTransform.offsetMin = Vector2.zero;
            f.rectTransform.offsetMax = Vector2.zero;
            var shine = Box(f.transform, "Shine", th.rounded, new Color(1, 1, 1, 0.25f), radius * 0.6f);
            shine.rectTransform.anchorMin = new Vector2(0, 0.55f);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.offsetMin = new Vector2(3, 0);
            shine.rectTransform.offsetMax = new Vector2(-3, -2);
            var bar = outer.gameObject.AddComponent<UIBar>();
            bar.fill = f.rectTransform;
            bar.fillImage = f;
            return bar;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
