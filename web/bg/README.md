# Ảnh nền xa theo mùa (tùy chọn)

Game tự vẽ sẵn ảnh nền đồi núi cho 4 mùa nên thư mục này có thể để trống.
Muốn dùng ảnh vẽ tay hoặc ảnh tạo riêng thì đặt vào đây đúng tên:

| Mùa | Tên file |
|---|---|
| Xuân | `xuan.png` |
| Hạ | `ha.png` |
| Thu | `thu.png` |
| Đông | `dong.png` |

Yêu cầu ảnh:
- PNG, khuyên dùng **4096 × 512** (tỉ lệ 8:1). Ảnh toàn cảnh 360°: mép trái và mép phải phải **nối liền** nhau.
- **Phần trời trong suốt** (alpha = 0). Game vẽ trời theo giờ thật (sáng, hoàng hôn, đêm có sao) ở phía sau ảnh.
- Đường chân trời (ngang mặt hồ) nằm ở khoảng **6%** chiều cao tính từ mép dưới. Phần dưới đó tô kín màu đồi/cỏ để không hở.
- Đỉnh núi cao nhất nên ở khoảng giữa ảnh trở xuống.

Mỗi lần vào game sẽ chọn ngẫu nhiên 1 mùa. Muốn xem thử 1 mùa: thêm `?season=xuan` (hoặc `ha`, `thu`, `dong`) vào cuối địa chỉ.
