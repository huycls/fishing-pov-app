using TMPro;
using UnityEngine;

namespace FishingPOV.UI
{
    /// <summary>
    /// Bộ nhận diện giao diện phong cách "casual game":
    ///  - Khung kem (giấy da) viền tối dày, bo góc vừa
    ///  - Tiêu đề dạng tấm ván gỗ nghiêng nhẹ
    ///  - Nút nổi 3D (mặt sáng + gờ tối phía dưới + vệt bóng), màu cam / xanh dương / xanh lá
    ///  - Chữ trắng viền nâu đậm + bóng đổ
    ///  - Thanh tiến độ rãnh tối, ruột cam
    /// Asset được tạo bởi menu "FishingPOV/2. Dựng scene câu cá mẫu". Đổi màu ở đây là đổi toàn bộ UI.
    /// </summary>
    [CreateAssetMenu(menuName = "FishingPOV/UI Theme", fileName = "UITheme")]
    public class UITheme : ScriptableObject
    {
        [Header("Sprite (9-slice) + font")]
        public Sprite rounded;
        public Sprite circle;
        [Tooltip("Font hoạt hình tròn trịa (vd. Baloo 2). Để trống = font mặc định của TMP.")]
        public TMP_FontAsset font;
        [Tooltip("Material chữ trắng viền nâu + bóng đổ (tự tạo khi dựng scene).")]
        public Material outlineMaterial;

        [Header("Khung")]
        public Color backdrop = Hex("141B22", 0.78f);
        public Color frameBorder = Hex("26303A");     // viền tối ngoài cùng
        public Color frameRim = Hex("E0BC90");        // viền trong nhạt của khung kem
        public Color panel = Hex("F5DAB4");           // nền kem của cửa sổ
        public Color panelLight = Hex("D8B48B");      // thẻ/dòng trong cửa sổ
        public Color cardBorder = Hex("A27A52");
        public Color tabOff = Hex("C9A57C");
        public Color chip = Hex("1D252D", 0.94f);     // ô số liệu nền tối trên HUD
        public Color track = Hex("5E5751");           // rãnh thanh tiến độ / công tắc

        [Header("Ván gỗ tiêu đề")]
        public Color plank = Hex("9B6335");
        public Color plankLight = Hex("B57A45");
        public Color plankDark = Hex("6E4321");

        [Header("Nút / nhấn")]
        public Color accent = Hex("FFA51E");          // cam: nút chính, xu
        public Color accentText = Color.white;        // chữ trên nút (luôn có viền)
        public Color teal = Hex("1F9BEB");            // xanh dương: nút phụ, XP
        public Color success = Hex("62CC3A");         // xanh lá: nút cộng, "On", hoàn hảo
        public Color warning = Hex("FFD23F");
        public Color danger = Hex("FF5A1F");          // cam đỏ: "Off", cảnh báo
        public Color neutral = Hex("4A5562");         // nút đóng, nút khóa

        [Header("Chữ")]
        public Color text = Color.white;              // chữ trên nền tối / nút (dùng kèm viền)
        public Color textDim = Hex("C9D3DA");
        public Color textDark = Hex("4B2F1C");        // chữ trên nền kem
        public Color textDarkDim = Hex("85624A");
        public Color outline = Hex("2A1C12");

        [Header("Độ hiếm: Thường, Khá hiếm, Hiếm, Cực hiếm, Huyền thoại")]
        public Color[] rarity =
        {
            Hex("B9A58C"), Hex("62CC3A"), Hex("1F9BEB"), Hex("A866F0"), Hex("FFB81E")
        };

        public static readonly string[] RarityNames = { "Thường", "Khá hiếm", "Hiếm", "Cực hiếm", "Huyền thoại" };

        public Color Rarity(int r) => rarity[Mathf.Clamp(r, 0, rarity.Length - 1)];
        public static string RarityName(int r) => RarityNames[Mathf.Clamp(r, 0, RarityNames.Length - 1)];
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        /// <summary>Màu gờ dưới của nút nổi (tối hơn mặt nút).</summary>
        public static Color Lip(Color face) => new Color(face.r * 0.72f, face.g * 0.62f, face.b * 0.6f, face.a);

        /// <summary>Đọc mã màu "RRGGBB" bằng C# thuần (an toàn khi gọi trong khởi tạo field của ScriptableObject).</summary>
        public static Color Hex(string hex, float alpha = 1f)
        {
            int v = System.Convert.ToInt32(hex, 16);
            return new Color(((v >> 16) & 0xFF) / 255f, ((v >> 8) & 0xFF) / 255f, (v & 0xFF) / 255f, alpha);
        }
    }
}
