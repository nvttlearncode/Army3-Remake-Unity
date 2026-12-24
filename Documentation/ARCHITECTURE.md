# Kiến trúc Army Reborn Offline

## Mục tiêu bản mẫu đầu

Một vòng chơi hoàn chỉnh trên Windows và Android:

`ngắm -> nạp lực -> bắn -> va chạm -> sát thương/phá đất -> bot bắn -> lượt mới`.

## Biên hệ thống

### Core

C# thuần, không tham chiếu `UnityEngine`:

- `WeaponDefinition`: thông số vũ khí.
- `ProjectileMotion`: tích phân quỹ đạo bước cố định.
- `DamageCalculator`: sát thương tâm nổ, phòng thủ và tự trúng.
- `TerrainMask`: collision/phá hủy địa hình xác định.
- `TurnStateMachine`: quyền điều khiển người và bot.

Core được kiểm thử bằng `dotnet` mà không cần mở Unity. Mục tiêu là cùng một
input luôn cho cùng kết quả trên PC và Android.

### Runtime

Lớp kết nối Core với Unity:

- hiển thị projectile và terrain texture;
- input bàn phím, chuột và cảm ứng;
- camera/UI;
- avatar, animation, âm thanh và VFX;
- save offline.

Runtime không được tự tạo công thức sát thương hoặc quỹ đạo thứ hai.

### Content

Ở mốc sau, dữ liệu sẽ chuyển sang ScriptableObject/JSON có version:

- weapons;
- equipment;
- characters/classes;
- maps;
- items;
- progression.

## Pipeline nhân vật

Mỗi rig thường có các slot ổn định: Head, Hair, Hat, Torso, UpperArm,
Forearm, Hand, Leg, Foot, Backpack và WeaponSocket. Animation clip điều khiển
xương; Sprite Library thay hình từng slot. Các hình thể khác biệt lớn như Hulk
dùng rig riêng nhưng tuân cùng interface gameplay.

VFX đạn/nổ/sét dùng frame animation hoặc particle; chúng không được vẽ sẵn vào
sprite nhân vật. Iron/Ultron có ThrusterSocket để dùng hiệu ứng phản lực chung.

## Quy tắc mobile

- Tỷ lệ logic landscape 16:9, safe area cho màn hình tai thỏ.
- Gameplay fixed step 60 Hz; rendering có thể thấp hơn trên máy yếu.
- Texture cuối dùng atlas và Android override phù hợp.
- ARM64 là target bắt buộc; APK debug được build từ những mốc đầu.
- Không đọc/ghi mạng trong chế độ offline.

