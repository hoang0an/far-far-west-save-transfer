# Far Far West — Công cụ chuyển Save đổi tài khoản

Công cụ nhỏ gọn dành cho Windows giúp chuyển file save của game **Far Far West** (phiên bản có mã hóa theo `SteamID` và kiểm tra checksum `FFWT`) từ tài khoản Steam/RevoltG này sang tài khoản khác mà **không bị báo lỗi "file lưu bị hỏng"**.

## Ưu điểm khi chia sẻ cho người khác
- Chỉ cần gửi duy nhất 1 file **`FarFarWestSaveTransfer.exe`** (~20–30 KB).
- Chạy trực tiếp trên Windows 10/11 (có sẵn .NET Framework 4.x), **không cần cài Python hay thư viện ngoài**.
- Tự động kiểm tra cấu trúc `GVAS` + checksum `FFWT CRC32` trước và sau khi chuyển.
- Hỗ trợ tự động sao lưu thư mục `SaveGames` cũ và dọn các file backup lệch `SteamID` để game không báo lỗi.

---

## Hướng dẫn sử dụng

### Chuẩn bị bắt buộc
1. **Thoát hẳn game *Far Far West***.
2. **Tắt Steam Cloud** cho *Far Far West* trên tài khoản mới (Steam → chuột phải game → *Properties* → *General* → tắt *Keep games saves in the Steam Cloud*) để Steam không tải lại save cũ trên cloud đè lên.
3. Nếu tài khoản mới chưa từng mở game lần nào: hãy mở game lên tới menu chính 1 lần rồi thoát ra để game tạo sẵn thông tin `SteamID` trong `%LOCALAPPDATA%\FarFarWest\Saved\SaveGames`.

### Cách 1: Chuyển save ngay trên cùng một máy (khi bạn đổi tài khoản)
1. Mở **`FarFarWestSaveTransfer.exe`**.
2. Ở mục **1. File save nguồn**: bấm **Chọn file...** (hoặc kéo thả file `<SteamID_cũ>.save` / `.save.bak` vào cửa sổ). Tool sẽ tự điền `SteamID nguồn` theo tên file và kiểm tra tính hợp lệ.
3. Ở mục **2. Tài khoản đích**: bấm **Tự nhận từ máy này** (hoặc tự nhập dãy số `SteamID` mới).
4. Chọn **Cài trực tiếp vào thư mục SaveGames của máy này** (giữ nguyên dấu tích tự sao lưu & dọn backup lệch ID).
5. Bấm **Chuyển đổi file Save** → xong! Mở lại game bằng tài khoản mới để chơi.

### Cách 2: Gửi file save của bạn cho bạn bè chơi cùng
- **Nếu bạn chuyển sẵn giúp bạn bè:**
  1. Chọn file save của bạn và `SteamID nguồn` là của bạn.
  2. Hỏi bạn bè dãy số `SteamID` của họ (tên file `<SteamID>.save` trong `%LOCALAPPDATA%\FarFarWest\Saved\SaveGames` trên máy họ), nhập vào ô `SteamID đích`.
  3. Chọn **Xuất ra thư mục khác (để gửi file cho người khác)**, bấm **Chuyển đổi file Save**.
  4. Gửi file `<SteamID_của_họ>.save` vừa xuất để họ chép vào `%LOCALAPPDATA%\FarFarWest\Saved\SaveGames` trên máy họ (nhớ bảo họ xóa các file `.save` / `backup_*.sav` cũ của ID khác nếu có).
- **Hoặc gửi thẳng file save của bạn + file `FarFarWestSaveTransfer.exe` cho họ tự chuyển trên máy họ.**

---

## Lưu ý về Windows SmartScreen & Mã nguồn mở
- Vì đây là file `.exe` tự biên dịch không có chữ ký số thương mại, khi gửi qua mạng lần đầu Windows có thể hiện cảnh báo *Windows protected your PC*. Người nhận chỉ cần bấm **More info** → **Run anyway**.
- Nếu muốn minh bạch tuyệt đối, bạn có thể gửi kèm toàn bộ các file `.cs` và `build.bat` để người nhận tự kiểm tra mã nguồn và chạy `build.bat` biên dịch lại trực tiếp trên máy của họ.
