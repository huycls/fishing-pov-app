# FishingPOV – Game câu cá góc nhìn thứ nhất (offline + bảng xếp hạng online)

Bộ source khởi đầu gồm:

- **`unity/`** – client Unity (C#): chơi hoàn toàn offline, lưu save mã hóa, sổ câu cá có chuỗi hash, tự đồng bộ khi có mạng.
- **`backend/`** – Firebase Cloud Functions (TypeScript): kiểm tra chống gian lận, bảng xếp hạng.

Ở dạng hiện tại, game đã chạy được trọn một vòng: **quăng cần → chờ cá cắn → giật → kéo cá → nhận thưởng → mua đồ / mở bãi mới → đồng bộ và xem bảng xếp hạng**.

Đồ họa theo phong cách **low-poly**. Toàn bộ mô hình (địa hình, cây, nhà, thuyền, tay, cần…) được **sinh bằng code**, không cần tải model ngoài. Khi có artist, bạn thay dần từng mesh mà không phải sửa logic.

---

## 1. Chạy client Unity

**Yêu cầu:** Unity 6 (6000.x) và Unity Hub.

1. Trong Unity Hub, tạo project mới từ template **Universal 3D** (URP).
2. Mở **Window → Package Manager** và kiểm tra đã có hai package sau (template thường có sẵn):
   - **Input System**. Nếu Unity hỏi bật backend mới thì chọn *Yes*, editor sẽ khởi động lại.
   - **uGUI / TextMeshPro**.
3. Chép thư mục `unity/Assets/_Project` vào thư mục `Assets/` của project.
4. Mở **Window → TextMeshPro → Import TMP Essential Resources**.
5. Chạy lần lượt hai lệnh trên menu **FishingPOV**:
   - **1. Tạo dữ liệu mẫu**: sinh 8 loài cá, 2 bãi câu, 10 vật phẩm, `GameDatabase` và `BackendConfig`.
   - **2. Dựng scene câu cá mẫu**: dựng cảnh hồ low-poly và giao diện vào `Assets/_Project/Scenes/Fishing_Lake.unity`, các tham chiếu đã được nối sẵn. Lệnh này cũng tự bật *Depth Texture* trong URP Asset (mặt nước cần để vẽ bọt mép bờ) và tạo hậu kỳ (bloom, chỉnh màu, viền tối).
6. Bấm **Play**.

**Cách chơi trong Editor (chuột thay ngón tay):**

| Thao tác | Ý nghĩa |
|---|---|
| Nhấn, kéo chuột **lên** nhanh rồi thả | Quăng cần. Kéo càng dài và nhanh thì quăng càng xa, lệch trái/phải để đổi hướng |
| Phao nhấp nhẹ | Cá đang rỉa mồi, **chưa** giật |
| Phao chìm hẳn + chữ "CÁ CẮN!" | **Click** ngay (trong khoảng 0,9 giây) |
| **Giữ** chuột | Quay máy thu dây. Khi thanh lực căng chuyển đỏ thì **thả ra** để khỏi đứt dây |
| Giữ chuột lúc đang chờ cá | Thu cần về |

Mẹo khi test:
- Bật `Reset Save In Editor` trên object `Systems → GameBootstrap` để mỗi lần Play là một hồ sơ mới.
- Chọn `Environment → DayNight` và đổi **Mode**:
  - `Fixed` rồi kéo `Fixed Hour` để xem cảnh ở một giờ bất kỳ, ví dụ 18h hoàng hôn hoặc 22h có sao và đom đóm.
  - `Accelerated` để xem ngày đêm trôi nhanh.
  - Loài cá cắn câu cũng đổi theo giờ của cảnh, nên có thể test cá đêm ngay ban ngày.
- Đổi `Seed` trong `SceneBuilder.cs` rồi chạy lại menu 2 để ra bố cục cây, đá khác.
- Bảng màu cả cảnh nằm ở đầu `LowPolyFactory.cs`, màu bầu trời theo giờ ở `DayNightCycle.DefaultKeys()`, màu giao diện ở asset `Data/UITheme`.

> **Font tiếng Việt:** nếu chữ có dấu bị ô vuông, tạo một Font Asset động (*Dynamic*) từ font hỗ trợ tiếng Việt như Be Vietnam Pro hoặc Roboto, rồi đặt làm *Default Font Asset* trong *Project Settings → TextMesh Pro*.

## 1b. Build APK để test trên Android

1. **Unity Hub → Installs →** bấm bánh răng của bản Unity 6 đang dùng **→ Add modules**, tích **Android Build Support**, **OpenJDK** và **Android SDK & NDK Tools**. Chỉ cần làm 1 lần.
2. Mở project, bấm menu **FishingPOV → 4. Build APK để test (Android)**. Lệnh này tự làm hết:
   - Tạo dữ liệu mẫu và dựng scene nếu chưa có, bật Depth Texture cho mức chất lượng Mobile.
   - Chỉnh Player Settings: màn dọc, IL2CPP + ARM64, quyền Internet, mã gói `com.fishingpov.cauca`.
   - Build ra `Builds/Android/CauCaThungLung.apk` và mở sẵn thư mục chứa file.
3. Chép file `.apk` sang điện thoại (Zalo, Drive hoặc cáp), mở ra và cho phép "cài ứng dụng từ nguồn không xác định".

**Cài thẳng lên máy:** bật *Gỡ lỗi USB* trên điện thoại, cắm cáp, rồi bấm **FishingPOV → 5. Build và cài lên điện thoại (USB)**. Unity tự build, cài và mở game.

Lần build đầu mất khoảng 10–20 phút (IL2CPP biên dịch C++), các lần sau nhanh hơn nhiều.

## 1c. Bản web (WebGL, chơi ngay trên trình duyệt)

Có 2 đường:
- **`web/index.html`**: bản web viết tay bằng WebGL2, một file duy nhất, không cần Unity. Cùng dữ liệu cá/đồ nghề, cùng cơ chế kéo cá, hoàn hảo, chất lượng,
  cảnh low-poly mịn, ngày/đêm theo giờ thật, giao diện màn ngang. Lưu tiến độ trong trình duyệt (localStorage). Bảng xếp hạng hiện là kỷ lục trên máy.
  Mở trực tiếp file hoặc đưa lên bất kỳ host tĩnh nào (GitHub Pages, Netlify, Firebase Hosting).
  Gồm 2 màn: **màn hình chính** (camera lượn quanh hồ, nhạc nền, nút Chơi ngay / Cửa hàng / Xếp hạng / Sổ cá) và **màn câu cá** (chỉ có nút Home góc dưới trái; thẻ câu được cá cũng có nút Home).
  **Chơi cùng bạn** (tối đa 3 người): màn hình chính → CHƠI CÙNG BẠN → nhập tên → Tạo phòng (nhận mã 5 ký tự, có nút sao chép link mời) hoặc nhập mã để Vào phòng.
  Đủ 2–3 người thì chủ phòng bấm Bắt đầu. Hai bạn kia đứng trên 2 bè gỗ hai bên, có tên phía trên đầu, cần câu chuyển động theo đúng lúc họ quăng/chờ/kéo/câu được.
  Góc phải có bảng xếp hạng ván. Ai câu đủ 5 con trước thì kết thúc ván, thắng theo tổng cân nặng. Kết nối bằng PeerJS (WebRTC, máy chủ phòng làm trọng tài), không cần backend riêng.
  **Lò rèn** (màn hình chính): dùng đá rèn mua ở Cửa hàng → Vật liệu để nâng cần câu +0 → +10. Đá sắt (+1..+4), đá bạc (+5..+7), đá vàng (+8..+10), kèm phí xu.
  Tỉ lệ thất bại tăng dần 0% → 80%; bùa may mắn giảm 15%. Thất bại chỉ mất vật liệu và phí, cần giữ nguyên cấp. Mỗi cấp +3% tầm quăng, +4% lực kéo, +2% giảm căng, +4% may mắn.
  **Ăn mừng khi câu được cá**: ngư dân hoạt hình bật nhảy, xoay người, tiếp đất dang tay, có pháo giấy và tiếng vỗ tay nhỏ (âm thanh tạo bằng code).
  **Bóng cá**: bóng cá bơi trên hồ (to = cá to, lấp lánh = cá hiếm); quăng gần bóng nào thì con đó bơi tới cắn. **Kéo cá có kỹ năng**: cá lao trái/phải thì giữ và kéo ngón tay (hoặc phím mũi tên) ngược hướng; cá lớn phóng khỏi mặt nước thì thả tay ra.
  **Rương báu & đồ lạ**: thỉnh thoảng kéo lên rương gỗ/bạc/vàng (xu, đá rèn, bùa) hoặc đồ lạ (ủng, lon, chai có thư chứa mẹo).
  **Cá trùm theo mùa**: Cá chép rồng (xuân), Cá lóc vua (hạ), Cá trê đỏ (thu), Cá hồi băng (đông); bóng phát sáng vàng vài phút xuất hiện một lần, cần rèn +5 trở lên.
  Điều khiển: vuốt lên để quăng (chuột kéo lên, hoặc giữ/thả Space; mũi tên trái/phải để ngắm), chạm để giật khi phao chìm, giữ để thu dây.
- **Menu FishingPOV → 6. Build WebGL**: build chính project Unity ra `Builds/WebGL` (cần module WebGL Build Support). Mở qua web server, ví dụ `python -m http.server`.

## 2. Bật đồng bộ online (Firebase)

Chưa làm bước này thì game vẫn chạy offline bình thường, HUD sẽ hiện "Chơi offline".

1. Tạo project trên [Firebase Console](https://console.firebase.google.com). Hàm Cloud Functions yêu cầu gói **Blaze** (trả theo mức dùng; quy mô nhỏ gần như miễn phí).
2. Vào **Authentication → Sign-in method** và bật **Anonymous**.
3. Tạo **Firestore Database**, chọn region `asia-southeast1` (Singapore).
4. Deploy backend:
   ```bash
   npm i -g firebase-tools
   cd backend
   # sửa .firebaserc: thay YOUR-FIREBASE-PROJECT-ID
   cd functions && npm install && npm test && cd ..
   firebase login
   firebase deploy --only functions,firestore
   ```
5. Trong Unity, mở `Assets/_Project/Data/BackendConfig` và điền:
   - `Firebase Api Key`: lấy ở *Project settings → General → Web API Key*
   - `Functions Base Url`: `https://asia-southeast1-<project-id>.cloudfunctions.net`

**Test local không tốn tiền:** chạy `npm run serve` trong `backend/functions` để dùng Emulator. Khi đó Auth emulator cần đổi URL trong `AuthService`; việc này nằm trong danh sách TODO.

## 3. Cấu trúc source

```
unity/Assets/_Project/Scripts/
├── Core/          GameBootstrap (khởi tạo, vòng lặp sync), GameServices (truy cập service)
├── Data/          ScriptableObject: FishSpecies, FishingSpot, RodData/LineData/BaitData, GameDatabase
├── Fishing/       FishingController (state machine 1 lượt câu), FishFight (mô phỏng kéo cá),
│                  FishRoller (chọn loài + size), FishingInput (vuốt/chạm/giữ), Bobber, RodRig,
│                  FishingLineVisual, Haptics
├── Progression/   ProgressionService: XP, cấp, xu, mở khóa, mua/trang bị
├── Save/          PlayerProfile, CatchRecord + CatchLedger (chuỗi hash), SaveSystem (AES)
├── Online/        AuthService (Firebase REST, không cần SDK), SyncService, LeaderboardService
├── Environment/   MeshBuilder + LowPolyFactory (+ .Alpine: vách đá, thông, nhà gỗ, thác...), LakeShape (hồ, suối, đồi),
│                  DayNightCycle (ngày/đêm theo giờ thật), WaterSurface + WaterRipples (sóng, gợn),
│                  Floater, Drifter, BirdFlock, FishJumper, DayNightToggle (sự sống trong cảnh)
├── UI/            UITheme (màu + sprite), UIFactory / UIAnim / UIBar (dựng UI và hiệu ứng),
│                  FishingHUD, CatchResultPanel, ShopPanel, LeaderboardPanel, SafeArea
└── Editor/        SampleContentCreator, SceneBuilder (dựng cả cảnh + UI), GameDataExporter

unity/Assets/_Project/Shaders/
├── LowPoly.shader        mặt phẳng đơn sắc, màu theo đỉnh, lay theo gió, bóng ngả màu lạnh
├── LowPolyWater.shader   sóng gãy khúc, nông/sâu, bọt mép bờ, vòng gợn, lấp lánh
├── GradientSky.shader    bầu trời 3 màu, mặt trời/trăng, sao nhấp nháy
└── Waterfall.shader      dòng thác chạy xuống, dải bọt trắng

backend/
├── functions/src/index.ts       submitCatches, getLeaderboard
├── functions/src/validate.ts    toàn bộ luật chống gian lận (thuần logic, có test)
├── functions/src/game_data.json thông số cá/bãi/đồ cho server
├── functions/test/              13 test cho phần kiểm tra
└── firestore.rules              chặn client ghi trực tiếp vào DB
```

## 4. Bối cảnh và giao diện

**Cảnh "Hồ thung lũng"** (phong cách low-poly núi rừng):

- **Chỗ đứng câu:** người chơi đứng trên cầu gỗ ở bờ nam hồ, hai bên là khóm cỏ cao mọc ra mép nước.
- **Thung lũng:** đồi cỏ xanh tươi dốc dần hai bên, đỉnh đồi ngả vàng. Trên sườn đồi có **vách đá khối** (phiến đá lớn góc cạnh xếp bậc, đôi chỗ có cỏ trên đỉnh).
- **Núi:** hai lớp núi đỉnh nhọn xám, núi cao có tuyết, xa dần thì mờ trong sương xanh.
- **Thác nước và suối:**
  - Thác cao khoảng 11 m đổ giữa hai vách đá, có bọt trắng và hơi nước ở chân thác.
  - Từ chân thác, suối uốn lượn chảy ra hồ. Hai bờ suối có đá và cỏ.
- **Cây cối:** thông nhiều tầng là chủ đạo, xen cây tán tròn nhỏ và bụi. Lá lay theo gió.
- **Làng gỗ** ở bờ trái phía xa:
  - 3 nhà gỗ ván nâu đỏ, mái dốc, **ống khói bốc khói**, có hiên và đống củi.
  - Hàng rào gỗ, lối đá bước dẫn xuống một bến nhỏ.
  - Ban đêm cửa sổ sáng đèn.
- **Chi tiết nhỏ:** tảng đá góc cạnh ven hồ, khúc gỗ đổ, súng nước nổi.
- **Sự sống:**
  - Mây trôi, đàn chim bay chữ V (ban ngày)
  - Cá nhảy khỏi mặt nước
  - Đom đóm ban đêm, bụi nắng ban ngày
- **Ngày/đêm theo giờ thật của điện thoại:** trời xanh nhạt mờ ban ngày, hoàng hôn cam, đêm có trăng và sao.
- **Muốn thêm chút chất Việt:** đổi `KeepVietnameseTouch = true` trong `SceneBuilder.cs` để thêm tre, dừa và thuyền có người chèo đội nón lá.
- **Tùy chỉnh địa hình** trong `LakeShape.cs`:
  - Độ sâu thung lũng: `HillSteepness`, `HillNoise`
  - Đường suối: mảng `Stream` (điểm cuối là chân thác)
  - Nền làng: `Flats`

**Giao diện** (phong cách game casual: khung kem viền tối, ván gỗ, nút nổi 3D):

- **Bảng màu:**
  - Nền tối xanh than
  - Khung giấy kem `#F5DAB4` viền tối dày `#26303A`, bên trong có thêm một viền nhạt
  - Thẻ dòng màu da bò
  - Nút cam `#FFA51E`, xanh dương `#1F9BEB`, xanh lá `#62CC3A`
  - Chữ trắng viền nâu đậm, có bóng đổ
- **Các khối dựng sẵn** trong `UIFactory`:
  - `Framed`: khung bo góc có viền, tùy chọn thêm viền trong
  - `MakeButton`: nút nổi gồm viền tối, gờ dưới tối hơn, mặt nút và vệt bóng
  - `Plank`: ván gỗ tiêu đề nghiêng nhẹ
  - `Bar`: thanh tiến độ rãnh tối, ruột có vệt bóng
  - `Disc`: huy hiệu tròn có viền
  - `CloseButton`: nút "×" xám đậm ở góc cửa sổ
- **HUD:**
  - Ô cấp độ có huy hiệu cam và thanh XP
  - Ô xu kèm nút "+" xanh lá (mở cửa hàng), ô số cá, ô trạng thái mạng
  - Bảng kéo cá khung kem: rãnh lực căng 3 vùng màu, kim trắng viền, dải "HOÀN HẢO" xanh lá
  - 3 nút dưới cùng: cam "CỬA HÀNG", xanh lá "SỔ CÁ", xanh dương "XẾP HẠNG"
- **Cửa sổ (Cửa hàng / Xếp hạng / Sổ tay cá / Thẻ cá):**
  - Tiêu đề là ván gỗ chồng lên mép khung, nút đóng ở góc
  - Tab là nút nổi: đang chọn màu cam, không chọn màu da bò
  - Thẻ cá có ván tiêu đề đổi màu theo độ hiếm
- **Font:** nên dùng font hoạt hình tròn trịa. Gợi ý **Baloo 2** (Google Fonts, giấy phép OFL); hãy kiểm tra font có đủ chữ tiếng Việt trước khi dùng.
  1. Tạo TMP Font Asset bằng *Window → TextMeshPro → Font Asset Creator*.
  2. Đặt vào thư mục `Assets/_Project/Fonts/`.
  3. Chạy lại menu 2: font và chữ viền được áp dụng tự động.
- **Chỉnh màu:** sửa giá trị mặc định trong `UITheme.cs`. Asset `Data/UITheme` được tạo lại mỗi lần chạy menu 2.

## 4a. Đồ họa "low-poly mịn" (mặc định)

Cảnh được dựng bằng code ở chế độ **mịn chi tiết**: nhiều đa giác hơn, đổ bóng mượt, có vân bề mặt.

| Vật thể | Bản mịn |
|---|---|
| Nhà gỗ | Tường khúc gỗ tròn xếp so le, mái ngói từng hàng, ống khói đá, hiên có cột, đống củi |
| Thông | 6 tầng tán, mép rủ, mặt dưới tối |
| Cây tán tròn | 1–3 cụm lá gồ ghề, cành phụ, sáng viền khi ngược nắng |
| Đá, vách đá | Khối bo tròn, vân phân tầng, rêu ở mặt trên, tảng rơi ở chân vách |
| Núi | Sườn mượt có gân, tuyết phủ theo độ dốc |
| Mặt đất | Chuyển màu mượt cỏ/cát/đá, lấm tấm cỏ khi nhìn gần, tối nhẹ ở chỗ trũng |
| Cỏ, hoa, súng | Lá cong 3 đốt, chuyển màu gốc→ngọn, hoa nhỏ |
| Mặt nước | Gợn nhỏ trôi theo thời gian, bọt mép bờ loang lổ, lấp lánh nắng |

**Cách hoạt động**
- `SmoothBuilder.cs`: dựng mesh có pháp tuyến mượt; mã chất liệu (`SurfaceKind`) ghi vào UV0.x.
- `LowPolyFactory.Smooth.cs`: bộ mesh mịn. Khi `LowPolyFactory.SmoothMode = true`, các hàm cũ (`Terrain`, `Tree`, `Rock`, `Cabin`...) tự trả về bản mịn, nên `SceneBuilder` không phải đổi chỗ gọi.
- `LowPoly.shader` (bản 2): dùng pháp tuyến của mesh, ánh sáng bán cầu + wrap mềm, viền sáng cho lá/cỏ, vân bề mặt bằng nhiễu (không tốn texture). Mesh phẳng cũ (tay, cần, thuyền, chim) vẫn giữ chất gãy cạnh.
- `LowPolyWater.shader`: thêm `_Smooth` (1 = mịn, 0 = phẳng như cũ).

**Đổi qua lại**: menu **FishingPOV → Đồ họa mịn chi tiết** (bỏ chọn = low-poly phẳng), rồi dựng lại scene.

**Hiệu năng**: khoảng 4–6 lần số đa giác so với bản phẳng; mặt đất dùng lưới chung đỉnh (~29k đỉnh). Nếu máy yếu bị tụt khung hình:
giảm `_Detail` hoặc `_DetailFade` trong material `LowPoly`, giảm `res` của `SmoothTerrain`, hoặc thêm LODGroup cho cây ở xa (xem mục 7).

## 4c. Màn hình ngang

Game chạy **ngang** (xoay được cả 2 chiều ngang, khóa dọc). Đặt tự động khi dựng scene và khi build APK.
- Canvas chuẩn 1920×1080, co giãn theo chiều cao: máy dài (19.5:9, 20:9) có thêm chỗ hai bên, giao diện không bị kéo.
- `CameraFovFit` giữ góc nhìn ngang ~84° trên mọi tỉ lệ màn (hình không bị giãn ở mép).
- Bố cục HUD: cấp độ + bãi câu + 3 nút menu ở cột trái; xu / số cá / đồng bộ ở góc phải trên;
  tay + cần ở góc phải dưới; bảng kéo cá, gợi ý, dấu "!" ở giữa. Thẻ cá chia 2 cột; cửa hàng/xếp hạng/sổ cá rộng 1400×900.
- Trong Editor: chọn Game view **1920x1080** (hoặc 2340x1080) để xem đúng.

## 4b. Cơ chế câu cá (Đợt 1, học từ Stardew Valley)

**5 kiểu vùng vẫy.** Mỗi loài có `behavior` trong asset `FishSpecies`. Thông số nằm ở `BehaviorProfile` trong `FishFight.cs`.

| Kiểu | Cảm giác khi kéo | Cách xử lý | Cá mẫu |
|---|---|---|---|
| Êm | Kéo đều, ít vùng | Dễ, hợp người mới | Cá chép |
| Thất thường | Kiểu cơ bản | Theo dõi lực căng | Cá rô phi |
| Lao sâu | Lực nặng, vùng dài, kéo dây ra nhanh | Kiên nhẫn, nhả dây đúng lúc | Cá trê, cá tra, cá tra dầu |
| Nổi lặn | Có nhịp thả lỏng đột ngột | Thu dây ngay khi cá lỏng, kẻo chùng dây sổng cá. HUD báo "CÁ THẢ LỎNG - THU DÂY!" | Cá chép vàng |
| Giật cục | Giật mạnh, ngắn, liên tục | Phản xạ nhanh | Cá lóc, cá lóc bông |

**Câu hoàn hảo:**
- Đạt hoàn hảo khi suốt lượt kéo không lần nào vào vùng đỏ (lực căng từ 85%) và không để dây chùng quá 1 giây.
- Trong lúc kéo, dải "HOÀN HẢO" hiện trên bảng kéo cá và rung rồi tắt khi lỡ.
- Phần thưởng: **x2 XP**, và nâng 1 bậc chất lượng nếu cá đã từ Bạc trở lên.

**Chất lượng cá:**
- 4 bậc: Thường, Bạc, Vàng, Bạch kim.
- Xét theo độ to so với trung bình của loài.
- Xu nhân lần lượt x1, x1.25, x1.5, x2.
- Chất lượng chỉ lưu trên máy, **không** gửi lên server, nên bảng xếp hạng không bị ảnh hưởng.

**Quăng càng xa, cá càng to:** khi quăng hết lực, trung bình size cá tăng thêm 0,35 độ lệch chuẩn (`FishRoller.DistanceSizeBonus`). Server vẫn kiểm tra giới hạn cân nặng như cũ.

**Sổ tay cá** (nút "SỔ CÁ" ở giữa dưới màn hình):
- Loài đã câu: số con, kỷ lục, chất lượng tốt nhất, số lần hoàn hảo, kiểu vùng vẫy.
- Loài chưa câu: hiện "???" kèm gợi ý bãi câu, giờ và mồi.

**Kết quả mô phỏng** với người chơi phản xạ chậm 0,25 giây, cần khởi đầu:

| Cá (kiểu) | Câu được | Hoàn hảo |
|---|---|---|
| Cá chép (Êm) | 100% | 81% |
| Cá trê (Lao sâu) | 100% | 16% |
| Cá chép vàng (Nổi lặn) | 99,7% | 25% |
| Cá lóc (Giật cục) | 94% | 4% |

Lên cần tầm trung thì tỉ lệ hoàn hảo của các loài thường lên 70–100%.

> Sau khi cập nhật source, chạy lại **menu 1** (để gán kiểu vùng vẫy cho cá mẫu) rồi **menu 2** (để dựng lại giao diện).

## 5. Luồng dữ liệu và chống gian lận

```
Câu được cá ──► CatchRecord {seq, loài, gram, mm, đồ, waitMs, fightMs, prevHash, hash}
            ──► lưu vào save (mã hóa)                               [offline]
Có mạng     ──► SyncService gửi các bản ghi "local" theo thứ tự seq
            ──► server: validateBatch()
                  1. chuỗi hash liền mạch, hash tính lại khớp
                  2. thời gian: không ở tương lai, không cũ hơn 14 ngày,
                     không câu nhanh hơn thời gian chờ + kéo
                  3. loài có ở bãi đó, cân nặng/chiều dài hợp lệ, đồ đã đủ điều kiện mở
                  4. cá to bất thường (> trung bình + 4σ) → "pending", không lên bảng cá to
            ──► server tự cộng điểm vào players/{uid}, speciesBests/...
```

Server không bao giờ nhận "tổng điểm" từ client. Thêm loài hoặc sửa thông số cá thì phải làm đủ 3 bước: sửa ScriptableObject → chạy **FishingPOV → 3. Export Game Data JSON** → lưu đè `backend/functions/src/game_data.json` → deploy lại.

## 6. Thêm nội dung

- **Loài cá mới:** *Create → FishingPOV → Fish Species*, đặt `id` không trùng, thêm vào `GameDatabase.species` và vào danh sách `fish` của bãi câu tương ứng.
- **Bãi câu mới:** *Create → FishingPOV → Fishing Spot*, rồi thêm vào `GameDatabase.spots`. Hiện các bãi dùng chung một scene; xem TODO.
- **Cân bằng gameplay:**
  - Cảm giác kéo cá: các hằng số đầu file `FishFight.cs`
  - Thưởng XP/xu: `ProgressionService.cs`
  - Tỉ lệ cá: `FishRoller.cs` và trọng số trong từng `FishingSpot`

## 7. Việc cần làm tiếp (gợi ý theo thứ tự)

- **LOD cho đồ họa mịn**: tạo LODGroup cho cây/đá (LOD1 = gọi bản phẳng với `SmoothMode = false`), tắt ở ~60 m.

**Giai đoạn 1: cảm giác chơi** (quan trọng nhất)
- [x] Cảnh low-poly núi rừng: vách đá, thác, suối, làng gỗ, nước, bầu trời, ngày/đêm, sự sống trong cảnh
- [x] Giao diện HUD, thẻ cá, cửa hàng, bảng xếp hạng
- [ ] Tay cầm cần có animation thật (quăng, quay máy); hiện chỉ xoay cả khối trong `RodRig`
- [ ] Lưới nước dày hơn ở gần người chơi; thêm mưa và gió đổi theo thời tiết
- [ ] Âm thanh: tiếng quăng, phao rơi, máy cuộn, cá quẫy, môi trường
- [ ] Rung chi tiết (Nice Vibrations / Core Haptics) thay cho `Handheld.Vibrate`
- [ ] Cảnh cận cá trong tay khi câu được + nút chụp ảnh chia sẻ
- [ ] Cho 5–10 người chơi thử, chỉnh lại `FishFight`

**Giai đoạn 2: nội dung và tiến trình**
- [x] Hành vi cá, câu hoàn hảo, chất lượng, size theo khoảng cách quăng, sổ tay cá (Đợt 1)
- [ ] Đợt 2: thời tiết cố định theo ngày + mùa theo tuần, cá huyền thoại, mồi tiêu hao, tackle có độ bền, rương báu
- [ ] Đợt 3: Bể cá làng (nộp bộ cá để mở khóa), giải câu cuối tuần trên server
- [ ] Mỗi bãi câu là một scene riêng (`FishingSpot.sceneName`) + màn chọn bãi
- [ ] Thành tựu, nhiệm vụ ngày
- [ ] Mồi tiêu hao theo số lượng, thời tiết ảnh hưởng tỉ lệ cá
- [ ] Icon cho vật phẩm và cá (hiện dùng huy hiệu bậc), avatar người chơi
- [ ] Đặt tên người chơi, màn cài đặt

**Giai đoạn 3: online và phát hành**
- [ ] Liên kết Google Play Games / Game Center (giữ dữ liệu khi đổi máy)
- [ ] Play Integrity API (Android) và App Attest (iOS) gửi kèm `submitCatches`
- [ ] Trang admin duyệt cá "pending", khóa tài khoản (`players/{uid}.banned = true`)
- [ ] Giới hạn số cá mỗi ngày phía server, bảng xếp hạng theo quốc gia / bạn bè
- [ ] Cloud Save (sao lưu tiến trình lên server)
- [ ] Firebase Analytics + Crashlytics, Remote Config cho thông số cân bằng
- [ ] Unity IAP + quảng cáo có thưởng

## 8. Lưu ý

- Mã C# **chưa được biên dịch trong Unity**, vì môi trường tạo source không có Unity. Lần mở đầu có thể gặp vài lỗi nhỏ do khác phiên bản API; Console sẽ chỉ rõ dòng lỗi.
- Phần backend đã chạy test (13/13 qua) cho toàn bộ luật kiểm tra trong `validate.ts`.
- **Hiệu năng:** cảnh có khoảng 600 vật thể nhưng dùng chung 1 material và static batching nên nhẹ. Nếu máy yếu bị giật:
  - Giảm `Shadow Distance` trong URP Asset
  - Tắt bóng của cây
  - Giảm số cây (`placed < 150` trong `SceneBuilder`) và số khóm cỏ
- **Font:** giao diện chỉ dùng các ký tự có sẵn trong font mặc định (chấm tròn ● thay cho ngôi sao). Nếu đổi sang font khác, hãy kiểm tra đủ chữ tiếng Việt.
- Mã hóa save chỉ để che mắt. An toàn của bảng xếp hạng dựa vào việc server kiểm tra từng bản ghi.
