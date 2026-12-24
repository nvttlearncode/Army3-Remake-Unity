# Army Reborn Offline

Project remake độc lập của game pháo binh theo lượt, dùng Unity 6.3 LTS và C#.
Client cũ chỉ là nguồn tham chiếu; project này không phụ thuộc server, DLL hay
cache của bản đã đóng cửa.

## Phiên bản công cụ

- Unity `6000.3.17f1` (Unity 6.3 LTS)
- Landscape `1280x720`, Windows + Android ARM64
- Gameplay core là C# thuần, không phụ thuộc `UnityEngine`
- Renderer/animation và input nằm ở lớp Runtime riêng

## Chạy kiểm thử lõi khi chưa cài Unity

```powershell
.\verify_remake.ps1
```

## Sau khi cài Unity

1. Mở Unity Hub và Add project from disk, chọn thư mục `remake`.
2. Mở bằng đúng nhánh Unity 6.3 LTS.
3. Editor tự tạo `Assets/ArmyRemake/Scenes/Prototype.unity` trong lần import đầu.
4. Mở scene đó và nhấn Play.

Menu `Army Remake` có các lệnh cấu hình project, reset scene, build Windows và
build APK Android. APK debug được xuất vào `Builds/Android`.

Điều khiển prototype:

- Sảnh: `A/D` hoặc phím trái/phải để đi dọc con đường; `E` để gặp NPC gần nhất.
- Có thể dùng nút cảm ứng hoặc chạm trực tiếp tên của một trong bốn NPC.
- `A/D`: di chuyển và quay mặt, tối đa 4 đơn vị mỗi lượt theo thanh năng lượng.
- `1/2/3`: chọn Súng trường, AT hoặc Laser.
- `W/S`: chỉnh góc.
- Giữ/thả `Space`: nạp lực và bắn.
- Chuột/cảm ứng: kéo từ nhân vật theo hướng bắn rồi thả.
- Các nút trên màn hình dùng được bằng chuột và cảm ứng.

Sảnh hiện có Quân nhu, Tình báo, Đội trưởng và Đại úy cùng cây menu mua đồ,
hành trang, trang bị, thông tin, tiềm năng, luyện tập, nâng cấp và ghép ngọc.
Chi tiết nằm trong `Documentation/LOBBY_DESIGN.md`.

Tiến trình và cài đặt tự lưu vào `save.json` trong `Application.persistentDataPath`
sau mỗi thay đổi. Bản liền trước giữ ở `save.json.bak`; file hỏng được giữ lại ở
`save.json.bad`. Muốn chơi lại từ đầu thì xóa cả `save.json` và `save.json.bak`.

## Nguyên tắc kiến trúc

- Gameplay không đọc trực tiếp hình ảnh hay Animator.
- Súng/map/nhân vật được định nghĩa bằng dữ liệu có ID ổn định.
- Mô phỏng dùng bước thời gian cố định để Windows và Android cho kết quả giống nhau.
- Hoạt ảnh cuối dùng rig 2D + sprite swap + frame VFX, không buộc mỗi nhân vật
  thành một dải PNG nguyên người.
