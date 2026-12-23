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

### AI agent

- [ ] Nhận diện yêu cầu và ngữ cảnh hội thoại để chọn tác vụ phù hợp; hỏi lại thông tin còn thiếu hoặc chưa rõ.
- [ ] Kết nối AI với các công cụ backend được phép để tra cứu sản phẩm, tồn kho và phiếu kho theo quyền của người dùng.
- [ ] Hỗ trợ nhập kho qua chat: thu thập phiếu, đợt, lô và nguyên liệu; kiểm tra dữ liệu, hiển thị bản xem trước và chờ người dùng xác nhận trước khi thực hiện tác vụ ghi.
- [ ] Lưu và tải lại lịch sử hội thoại theo người dùng; hiện lịch sử chỉ được giữ ở trình duyệt.
- [ ] Kiểm thử hội thoại nhiều lượt, thiếu thông tin, dữ liệu không hợp lệ, phân quyền và thao tác xác nhận nhập kho.

### Nguyên liệu và thực đơn

- [x] Thêm giao diện sửa nguyên liệu: tên, SKU, đơn vị và trạng thái; API riêng giữ nguyên ngưỡng tồn và báo lỗi trùng SKU.
- [x] Cho phép sửa giá của size đã gắn với món; bổ sung API và kiểm tra dữ liệu, giữ nguyên giá đơn đã lưu.
- [x] Cho phép sửa nhóm món, size, nhóm tùy chọn và lựa chọn/topping, bao gồm giá phụ thu và giới hạn lựa chọn.
- [x] Kiểm thử trên giao diện và API các thay đổi nguyên liệu, giá và phân loại, làm mới dữ liệu sau khi lưu; hồi quy LocalDB 11/11, TypeScript và lint thành công.

### Thông báo và tìm kiếm

- [x] Kết nối chuông thông báo với dữ liệu thực theo tài khoản; lưu trạng thái đã đọc và cập nhật thời gian thực qua WebSocket khi xác nhận nhập/xuất kho.
- [x] Tìm kiếm nguyên liệu, món, phiếu nhập/xuất và mã đơn bán theo quyền trên toàn bộ dữ liệu, hiển thị tối đa 100 kết quả và điều hướng đến bản ghi.
- [x] Kiểm thử tìm kiếm, trạng thái rỗng, yêu cầu không hợp lệ, phân quyền, trạng thái đã đọc theo người dùng và tín hiệu WebSocket; kiểm tra trực tiếp chuông, tìm kiếm và điều hướng trên giao diện.

### Kiểm thử giao diện

- [ ] Kiểm thử đầy đủ từng luồng nhập Excel, đơn bán và công thức trên cả desktop và mobile; hiện đã kiểm tra một phần trên hai kích thước giả lập, chưa kiểm tra thiết bị thật.
- [ ] Cập nhật file Excel kết quả kiểm thử sau khi hoàn thành các trường hợp mới, ghi rõ môi trường và kết quả thực tế.
