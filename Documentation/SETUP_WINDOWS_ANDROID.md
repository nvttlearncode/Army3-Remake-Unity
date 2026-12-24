# Thiết lập Windows và Android

Máy được kiểm tra ngày 13/08/2026 chỉ còn khoảng 17,3 GB trống ở ổ C. Không nên
cài Unity kèm Android trước khi có ít nhất 40 GB trống; 60 GB là mức an toàn.

## Cài đặt qua Unity Hub

1. Unity Hub.
2. Unity Editor `6000.3.17f1` hoặc patch mới hơn trong đúng nhánh 6000.3 LTS.
3. Module `Android Build Support`.
4. Hai module con `Android SDK & NDK Tools` và `OpenJDK`.
5. `Windows Build Support (IL2CPP)` có thể thêm sau.

Không trỏ Unity sang Java 17/Android Studio có sẵn trong lần đầu; dùng bộ do
Hub cung cấp để SDK/NDK/JDK đúng ma trận phiên bản Unity.

## Mở project

Trong Hub chọn Add/Open project from disk và trỏ tới thư mục `remake`. Lần mở
đầu Package Manager cài `2D Animation 13.x` và `PSD Importer 12.x`, sau đó script
Editor tự tạo scene `Assets/ArmyRemake/Scenes/Prototype.unity`.

Nếu scene không tự xuất hiện, chọn menu:

`Army Remake > Create or Reset Prototype Scene`.

## Android

Trên điện thoại bật Developer options và USB debugging. Trong Unity chuyển build
profile sang Android, chọn ARM64 và dùng Build And Run để tạo APK debug.

