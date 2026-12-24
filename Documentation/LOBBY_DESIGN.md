# Thiết kế sảnh dọc con đường

## Luồng màn hình

`GameFlowController` sở hữu một `PlayerProfile` và `EquipmentCatalog` duy nhất trong
suốt phiên chơi:

1. Khởi động vào sảnh.
2. Người chơi đi dọc con đường, dùng NPC và thay trang bị.
3. Đội trưởng mở chế độ Luyện tập.
4. Trận đấu đọc vũ khí cùng tổng chỉ số đang trang bị.
5. Khi một bên hết HP, nút `Trở về sảnh` xuất hiện.
6. Sảnh được dựng lại nhưng hồ sơ, tiền, kho và trang bị vẫn được giữ nguyên.

Mọi object của sảnh hoặc trận là con của screen tương ứng. Khi chuyển màn, screen
cũ bị hủy toàn bộ để không còn nền, NPC, đạn hay UI cũ chồng lên màn mới.

## Không gian sảnh

- Con đường ngang từ `x = -17.5` đến `x = 17.5`.
- Nhân vật xuất hiện tại giữa đường; camera cuộn theo nhân vật.
- Bốn NPC có vị trí cố định và khoảng cách đủ để nhận diện riêng:
  - Quân nhu: `x = -12`.
  - Tình báo: `x = -4`.
  - Đội trưởng: `x = 5`.
  - Đại úy: `x = 13`.
- NPC có animation thở độc lập. Hình khối hiện tại chỉ là placeholder và có thể
  thay bằng rig/sprite mà không đổi vai trò hay menu.
- Có thể tương tác bằng phím `E`, nút cảm ứng khi đứng gần, hoặc chạm trực tiếp
  nút tên NPC trên màn hình.

## Cây chức năng

### Menu sảnh

- Bắt đầu -> Đội trưởng.
- Cửa hàng -> Quân nhu.
- Thông tin -> hồ sơ cá nhân.
- Chức năng -> Đại úy.
- Tài khoản -> hồ sơ offline; save/load sẽ được nối ở mốc tiếp theo.

### Quân nhu

- Quân trang: Nón, Áo, Quần, Ba lô.
- Vũ khí.
- Vật phẩm hỗ trợ.
- Tóc.

### Tình báo

- Thông tin và tổng chỉ số.
- Cộng điểm tiềm năng.
- Danh sách nhiệm vụ offline.

### Đội trưởng

- Chiến đấu.
- Luyện tập.
- Hướng dẫn điều khiển.

### Đại úy

- Hành trang.
- Trang bị.
- Nâng cấp đến `+10`.
- Ghép ngọc và chỉ số cộng thêm.

## Dữ liệu trang bị

Mỗi món có ID riêng và không dùng chung record, kể cả các phần cùng bộ. Các slot:

- `Head`, `Body`, `Legs`, `Backpack`, `Hair`, `Weapon`, `Support`.
- Chỉ số: `Health`, `Attack`, `Defense`, `Luck`.
- Thuộc tính mua: giá, loại tiền, cấp yêu cầu, tier và mô tả.
- Vũ khí gắn thêm `WeaponDefinition` để trận đấu đọc quỹ đạo và sát thương.

Catalog prototype có 27 record: năm bộ SWAT/SAS/CYBER/SEAL/DELTA, hai kiểu tóc,
ba vũ khí và hai vật phẩm hỗ trợ. Chỉ số hiện là baseline cân bằng theo vai trò;
khi tìm được số gốc chỉ cần thay catalog, không cần sửa UI hoặc hệ thống trang bị.
