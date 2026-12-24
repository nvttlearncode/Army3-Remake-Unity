# Lỗi và phần chưa kiểm tra của M1

Cập nhật: 2026-12-25, nhánh `feat/m1-luyen-tap` (PR #1).

## Còn mở

Chưa có lỗi nào đã xác nhận mà chưa sửa. Các phần dưới đây **chưa được kiểm tra**
vì máy phát triển không có Unity Editor, nên có thể còn lỗi.

| Phần | Cần kiểm tra trong Unity `6000.3.17f1` |
|---|---|
| Giao diện trận và sảnh | Chữ, thanh HP/lực/năng lượng, nút chọn súng có bị chồng hoặc tràn ở 1280x720 và cửa sổ cao 360 px |
| Hiệu ứng | Đạn, vệt bay và vụ nổ của ba súng hiện đúng vị trí, đúng hướng và tự biến mất |
| Điều khiển | Kéo chuột/cảm ứng để bắn, quay mặt hai phía, độ nhạy kéo |
| Lưu bằng `JsonUtility` thật | Mua đồ, thoát, mở lại thì tiến trình và cài đặt còn nguyên. Bộ kiểm tra lõi dùng `System.Text.Json` |
| Cảnh báo lưu thất bại | Dòng cảnh báo và nút LƯU LẠI hiện trên thanh đầu của sảnh |
| Giới hạn 30/60 khung hình | Có hiệu lực trên Windows sau khi tắt VSync |
| Android | Build APK, tốc độ bot tính đường đạn, `File.Replace` khi lưu |

Hạn chế đã biết: hố đạn nằm sát bậc thang có thể quá dốc để leo ra. Người chơi vẫn
bắn được nên trận không bị kẹt.

## Đã sửa

| Lỗi | Cách sửa |
|---|---|
| Đạn bay cao quá 9 đơn vị biến mất giữa đường | `BattleMap.IsOutOfBounds` không giới hạn phía trên |
| Bot ngắm theo vị trí nòng trước khi xoay súng nên bắn lệch | Dùng `MuzzleAt(angle)` cho cả tính toán và phát bắn |
| Đạn chạm đất trước vẫn tính là trúng người | `ShotSimulator.Detect` cắt đoạn bay tại điểm chạm đất |
| Nhân vật dưới dầm bị kéo lên mặt dầm | `BattleMap.SurfaceY` chỉ xét mặt đất phía dưới nhân vật |
| Lưu thất bại nhưng người chơi không biết | `GameFlowController.SaveError` hiện trong sảnh, có nút LƯU LẠI |
| Mất điện có thể làm mất save vừa ghi | `SaveFile.Write` đẩy dữ liệu xuống ổ đĩa trước khi thay file |
| Cài đặt khung hình bị VSync bỏ qua trên Windows | Đặt `QualitySettings.vSyncCount = 0` |
| Nút Cài đặt nằm ngoài cửa sổ thấp | Menu sảnh co theo chiều cao |
