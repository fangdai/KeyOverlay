# KeyOverlay

Overlay hiện bàn phím, chuột và tay cầm trên màn hình, phím đang nhấn sẽ sáng lên. Dùng khi quay video game.

🇬🇧 [English](README.md)

![KeyOverlay](docs/overlay.png)

Tải `KeyOverlay.exe` ở trang [Releases](../../releases), mở là chạy, không cần cài đặt.

## Chạy
Giao diện có tiếng Việt và tiếng Anh, tự theo ngôn ngữ Windows. Đổi trong menu **Ngôn ngữ / Language**.

Mở `KeyOverlay.exe`. Icon của app nằm ở khay hệ thống (góc dưới phải).

## Thao tác
- Kéo thanh chấm phía trên hoặc kéo một phím bất kỳ để di chuyển khung.
- Kéo ô ở góc dưới phải để đổi kích thước.
- Chuột phải lên khung (hoặc lên icon ở khay) để mở menu.
- `Ctrl+Alt+K`: khóa / mở khóa (khi khóa thì chuột bấm xuyên qua overlay).
- `Ctrl+Alt+H`: ẩn / hiện overlay.

## Các tùy chọn trong menu
- **Cách hiển thị**: *Chung một khung*, hoặc *Tách riêng từng phần* (bàn phím, chuột, tay cầm, WPM, lịch sử mỗi phần một khung, mỗi khung kéo và đổi cỡ riêng).
- **Bàn phím**: Đầy đủ + Numpad / Đầy đủ / Chỉ khối chính / Gọn / Tối giản WASD / Mũi tên + Z X C / Ẩn.
- **Chuột**, **WPM / APM / KPS**, **Lịch sử phím**: bật hoặc tắt từng phần.
- **Thời gian giữ phím**: phím giữ lâu hơn 0,3 giây sẽ hiện số giây đang giữ. Lịch sử phím ghi lại, ví dụ `W 1.8s`.
- **Bản đồ nhiệt**: tô màu phím theo số lần nhấn (xám → xanh → vàng → đỏ), có thể hiện số lần nhấn trên phím, lưu ảnh PNG, hoặc xóa số liệu để đếm lại.
- **Tay cầm**: hiện tay cầm, chọn tay cầm nếu cắm nhiều cái, dò lại, đổi kiểu nhãn nút (tự nhận / Xbox / PlayStation / Nintendo).
- **Kích thước**, **Độ đậm**, **Màu phím nhấn**.

- **Nền cho OBS (chroma key)**: chọn nền xanh lá / xanh dương / hồng / đen. Mỗi khung thành cửa sổ thường để OBS bắt.
- **Giao diện & hiệu ứng**: phím tối / phím sáng / chỉ viền, hiệu ứng gợn sóng khi nhấn, chế độ *chỉ hiện phím đang bấm*, vòng hướng di chuyển chuột.
- **Tự ẩn khi không thao tác**: sau 3/5/10/30 giây không bấm gì thì overlay ẩn, bấm lại là hiện (chỉ khi đã khóa hoặc đang dùng nền OBS).
- **Phiên & thống kê**: bắt đầu phiên mới, xuất số lần nhấn ra CSV (mở bằng Excel), mở thư mục app.
- **Khởi động cùng Windows**.

## Dùng với OBS
1. Menu **Nền cho OBS** → **Nền xanh lá**.
2. OBS: Sources → + → **Window Capture** → chọn cửa sổ `Key Overlay - ...`. Capture Method chọn *Windows 10 (1903 and up)* để quay được cả khi cửa sổ bị game che.
3. Chuột phải source → Filters → + **Chroma Key** → Key Color Type: Green. (Nền đen thì dùng Luma Key hoặc Blending mode Screen.)
4. Không thu nhỏ (minimize) cửa sổ KeyOverlay. Khóa (`Ctrl+Alt+K`) để ẩn thanh kéo khỏi hình quay.

## Bố cục tự tạo
Menu **Bàn phím** → **Mở file bố cục tự tạo…** sẽ tạo file `custom_layout.txt` có sẵn ví dụ và hướng dẫn. Mỗi dòng có dạng:
```
Nhãn | Phím | X | Y | Rộng | Cao | round
```
Ví dụ `Q | Q | 0 | 0`, `Space | Space | 0 | 2 | 4 | 0.9`, `Chuột trái | LMB | 4 | 2 | 1.4 | 0.9`, `A | PadA | 6 | 2 | 0.9 | 0.9 | round`.
Sửa xong thì lưu file, rồi chọn **Tải lại bố cục tự tạo**.

## Phím tắt
| Phím | Chức năng |
|---|---|
| `Ctrl+Alt+K` | Khóa / mở khóa |
| `Ctrl+Alt+H` | Ẩn / hiện |
| `Ctrl+Alt+G` | Bật / tắt nền OBS |
| `Ctrl+Alt+R` | Bắt đầu phiên mới (xóa số liệu, đồng hồ về 0) |

## Thống kê
- **WPM**: tốc độ gõ chữ, tính theo 10 giây gần nhất (5 ký tự = 1 từ).
- **APM**: số thao tác mỗi phút (phím, nút chuột, nút tay cầm), cũng tính theo 10 giây gần nhất.
- **KPS**: số lần nhấn trong 1 giây vừa qua. **Đỉnh** là KPS cao nhất trong phiên.
- **Tổng**: tổng số lần nhấn trong phiên. **Phiên**: thời gian từ lúc mở app hoặc từ lúc bắt đầu phiên mới.

## Tay cầm
- **Xbox và tay cầm XInput**: đọc qua XInput, hiện loại tay cầm (gamepad, vô lăng, arcade stick…) và có dây hay không dây.
- **PS4 / PS5 / Switch Pro / tay cầm thường**: đọc qua DirectInput (WinMM), nhận dạng theo mã VID:PID và tự đổi nhãn nút (× ○ □ △, L1/R2, Share/Options… hoặc B A Y X, ZL/ZR).
- Nếu nút hiện lệch vị trí, đổi **Kiểu nhãn nút** trong menu Tay cầm. Nếu tay cầm PS không hiện, có thể bật Steam Input hoặc DS4Windows để nó chạy như tay cầm Xbox.

## Build lại
Chạy `build.ps1` (dùng csc.exe có sẵn trong Windows). Cài đặt và vị trí các khung được lưu ở `KeyOverlay.ini` cạnh file exe. Ảnh bản đồ nhiệt cũng được lưu vào thư mục này.
