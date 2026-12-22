# Công việc quản lý quán cà phê

Phạm vi là hệ thống quản lý nội bộ. Thanh toán nằm ngoài đợt triển khai. Dấu hoàn thành thể hiện chức năng đã được triển khai và có kiểm tra phù hợp; các mục chưa kiểm thử đầy đủ được giữ riêng bên dưới.

## Đã hoàn thành

- [x] Lưu và xem đơn bán; hoàn thành hoặc hủy đơn đang xử lý, kiểm tra quyền cơ bản.
- [x] Quản lý công thức nguyên liệu cho size và topping.
- [x] Trừ nguyên liệu khi hoàn thành đơn, ưu tiên lô còn hạn gần nhất; kiểm tra thiếu công thức, thiếu tồn và yêu cầu xử lý đồng thời.
- [x] Ghi và hiển thị lịch sử biến động kho, bao gồm phiếu xuất tạo từ đơn bán.
- [x] Báo cáo số đơn và giá trị đơn theo ngày, ghi rõ số liệu chưa thể hiện thanh toán.
- [x] Tải mẫu Excel, kiểm tra dữ liệu từng dòng, xem trước và tạo đợt nhập nháp; xác nhận đợt riêng để tăng tồn.
- [x] Lối tắt từ khung chat đến màn hình nhập Excel.
- [x] Kiểm thử hồi quy backend trên LocalDB riêng cho đơn bán, công thức, trừ kho, lịch sử biến động và API nhập Excel. Lần chạy gần nhất đạt 11/11.
- [x] Đã chạy kiểm tra TypeScript và lint frontend sau khi bổ sung luồng nhập Excel.
- [x] Kiểm thử giới hạn số lượng tùy chọn trong đơn bán, gồm thiếu lựa chọn, vượt giới hạn và trường hợp hợp lệ.
- [x] Kiểm kê, ghi nhận hao hụt và điều chỉnh tồn theo lô, lưu lý do và phát hiện số liệu tồn đã thay đổi.
- [x] Thêm, sửa, khóa tài khoản nhân viên; tạo và sửa vai trò, phân quyền và gán vai trò. Bảo vệ tài khoản đang dùng và quản trị viên cuối cùng.
- [x] Kiểm tra quyền các nhóm API kho, thực đơn, đơn bán, nhân viên và chat; người tạo phiếu kho được xác định từ phiên đăng nhập.
- [x] Kiểm tra TypeScript và lint sau các thay đổi kiểm kê, nhân viên và phân quyền.
- [x] Quản lý ảnh riêng, chỉnh sửa thông tin và trạng thái món trong thực đơn; kiểm tra ảnh, cập nhật và ngừng bán trên giao diện.
- [x] Cài đặt tên, điện thoại, địa chỉ quán và ngưỡng cảnh báo cho từng nguyên liệu.
- [x] Kiểm tra giao diện: tạo và hủy đơn kiểm thử, lưu công thức; nhập Excel tạo đợt nháp; xem các luồng ở hai kích thước giả lập và thử chọn món, xem trước Excel trên mobile.
- [x] Cập nhật file Excel kết quả kiểm thử trong Downloads, ghi rõ phạm vi đã thử và các phần chưa thử đầy đủ.

## Còn lại

- [ ] AI hiểu hội thoại, tra cứu dữ liệu, hỏi thông tin thiếu và hỗ trợ xem trước, xác nhận tác vụ nhập kho.
- [ ] Kiểm thử đầy đủ từng luồng nhập Excel, đơn bán và công thức trên cả desktop và mobile; hiện đã kiểm tra một phần trên hai kích thước giả lập, chưa kiểm tra thiết bị thật.
