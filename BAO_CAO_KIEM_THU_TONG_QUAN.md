# Kiểm thử tổng quan

## Kết quả thực tế

- Backend: `dotnet test be.tests/be.tests.csproj --no-restore` với `INVENTORY_TEST_LOCALDB=1`, dùng LocalDB kiểm thử riêng: **12 đạt, 0 lỗi, 0 bỏ qua**. Các ca bao gồm xác thực, API và kiểm thử SQL; đây là số ca của bộ test hiện có, không chứng minh mọi luồng đã được bao phủ.
- Frontend: `npx tsc --noEmit -p tsconfig.app.json` và `npm run lint` đều đạt. Project chưa có lệnh hoặc bộ kiểm thử frontend tự động trong `package.json`.
- Phụ thuộc: `npm audit --omit=dev` không báo lỗ hổng trong dependency production; `dotnet list be/be.csproj package --vulnerable --include-transitive` không báo gói NuGet có lỗ hổng. Hai kiểm tra này chỉ phản ánh dữ liệu kiểm tra và phạm vi gói tại thời điểm chạy.
- Kiểm tra trực tiếp trên trình duyệt: có thể đăng xuất, đăng nhập lại tài khoản kiểm thử; câu trả lời chat định dạng danh sách được hiển thị. Đã tái hiện hai lỗi dưới đây.

## Lỗi cần sửa

1. **Cao — nội dung chat còn hiển thị sau khi đăng xuất.** Đã tái hiện trước khi sửa. Sau khi tách giao diện nghiệp vụ theo phiên, thử gửi tin nhắn, đăng xuất và đăng nhập lại: nội dung cũ không còn hiển thị. Cần tiếp tục kiểm thử đổi tài khoản và phản hồi đến muộn sau khi đổi phiên trước khi đóng lỗi. Xem `fe/src/App.tsx`.
2. **Cao — chatbot hiểu sai câu phủ định thành tra cứu tồn kho.** Gửi `Tôi không muốn xem tồn kho TEST-SP-001`; hệ thống vẫn trả số tồn của nguyên liệu. Logic hiện chọn nhánh tra cứu khi câu chứa chữ `tồn`. Cần phân biệt ý định, xử lý phủ định và hỏi lại khi mơ hồ. Xem `be/Features/AiChat/AiChatEndpoints.cs`.

## Chưa hoàn thành hoặc chưa xác minh đầy đủ

- AI chưa có quy trình nhập kho qua chat và xác nhận, tra cứu phiếu, hay lịch sử được lưu và tải lại theo người dùng. API lịch sử mới chỉ được thêm một phần; schema liên quan chưa áp dụng trên database phát triển và giao diện chưa kết nối.
- Chưa kiểm thử toàn bộ thao tác giao diện trên desktop, mobile và thiết bị thật; chưa có bộ test UI tự động. Cần tiếp tục kiểm thử các luồng nhập Excel, đơn bán, công thức, kho, nhân viên, thực đơn, thông báo, tìm kiếm và phân quyền, bao gồm dữ liệu lỗi và trạng thái rỗng.
- Bộ test backend hiện có đã chạy trước khi lập báo cáo. Sau thay đổi trang đăng nhập đã chạy TypeScript, lint và kiểm tra trực tiếp đăng nhập sai, đăng nhập đúng, đăng xuất, tải lại phiên và giao diện mobile giả lập. Chưa thử hồi quy đầy đủ toàn bộ project hoặc tình huống chat trả lời muộn; lỗi nhận diện phủ định chưa được sửa. Không xem kết quả 12/12 là xác nhận toàn bộ project không còn lỗi.
- Thanh toán vẫn ngoài phạm vi theo yêu cầu trước đó.
