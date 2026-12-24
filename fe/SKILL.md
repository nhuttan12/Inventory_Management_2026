---
name: inventory-frontend-conventions
description: Quy ước phát triển frontend React, TypeScript và Vite theo feature cho hệ thống quản lý kho và AI chat.
---

# Quy ước frontend

Áp dụng khi phát triển trong `fe/`. Đây là Nx workspace; ứng dụng React + TypeScript + Vite nằm tại `apps/web/`, ứng dụng React Native tại `apps/mobile/`. Các đường dẫn `src/` trong phần quy ước web của tài liệu này được tính từ `apps/web/`. Chỉ tạo thư viện dùng chung khi thực sự cần; không chia sẻ component DOM trực tiếp với React Native. Ưu tiên yêu cầu trực tiếp của người dùng và quy ước bắt buộc khác của repository nếu có.

## Cấu trúc theo feature

```text
src/
├── app/                         # Khởi tạo ứng dụng, providers, routing, layout
│   ├── App.tsx
│   └── providers/
├── features/
│   ├── products/                # Danh mục sản phẩm
│   │   ├── api/                # Lời gọi API của feature
│   │   ├── components/         # UI chỉ dùng trong feature
│   │   ├── hooks/
│   │   ├── pages/
│   │   ├── types/
│   │   └── index.ts            # Public API khi cần dùng từ bên ngoài
│   ├── warehouses/             # Kho và tồn kho
│   ├── stock-documents/        # Phiếu nhập/xuất
│   └── ai-chat/                # Hội thoại, tải mẫu và gửi Excel
├── shared/
│   ├── api/                    # HTTP client và lỗi dùng chung
│   ├── components/             # UI trung lập, tái sử dụng thực sự
│   ├── hooks/
│   ├── types/
│   └── utils/
├── assets/
├── main.tsx
└── index.css
```

Không bắt buộc tạo tất cả thư mục con cho feature nhỏ. Khi chuyển từ cấu trúc hiện tại sang cấu trúc này, cập nhật import và entry point tương ứng; không di chuyển chỉ để phù hợp sơ đồ nếu chưa cần.

## Ranh giới phụ thuộc

- `app` lắp ghép các feature và `shared`; feature được dùng `shared`, nhưng `shared` không import feature hoặc `app`.
- Hạn chế feature import trực tiếp nội bộ của feature khác. Nếu cần, import qua `features/<ten-feature>/index.ts`; tránh vòng phụ thuộc. Logic nghiệp vụ được phối hợp ở `app` hoặc qua API chung khi phù hợp.
- Component phục vụ một nghiệp vụ nằm trong feature; chỉ đưa vào `shared` khi trung lập và được tái sử dụng. Không tạo `shared` như nơi chứa code chưa biết đặt ở đâu.
- Giữ API call, chuyển đổi dữ liệu và logic hiển thị tách biệt theo mức độ phức tạp; tránh đưa toàn bộ xử lý vào page.

## Đặt tên

- Thư mục feature: `kebab-case` theo nghiệp vụ, số nhiều khi là danh mục (`products`, `stock-documents`, `ai-chat`).
- React component và file component: `PascalCase`, ví dụ `ProductTable.tsx`, `ChatMessage.tsx`; page có hậu tố `Page`, ví dụ `ProductListPage.tsx`.
- Hook: `use` + PascalCase, file `useProductList.ts`; hàm/biến `camelCase`; kiểu/interface `PascalCase`, ví dụ `Product`, `CreateReceiptRequest`.
- File API, helper và type không chứa component dùng `camelCase`, ví dụ `productApi.ts`, `formatQuantity.ts`, `productTypes.ts`. Component CSS dùng `ProductTable.module.css` nếu dùng CSS Modules.
- Dùng Tailwind CSS qua plugin `@tailwindcss/vite` và `@import "tailwindcss"` tại `src/index.css`. Ưu tiên utility class trong component; chỉ giữ CSS riêng cho global, keyframes hoặc trường hợp utility không thể diễn đạt hợp lý. `App.css` là CSS dashboard cũ, chuyển dần khi chỉnh sửa.
- Dùng `shared/components/LibText/LibText` cho văn bản, chọn `as="h1"`, `as="p"`, ... đúng ngữ nghĩa; dùng `LibButton` cho nút (mặc định `type="button"`, khai báo `type="submit"` với form). Thẻ form, label, input, dialog và cấu trúc ngữ nghĩa vẫn cần được dùng đúng mục đích.
- Dùng `shared/components/LibLabel/LibLabel` cho nhãn trạng thái: `completed` màu xanh, `inProgress` màu vàng, `error` màu đỏ và `neutral` cho trạng thái trung tính như bản nháp. Luôn hiển thị nội dung trạng thái bằng chữ, không chỉ dùng màu.
- Dùng `shared/components/LibInput/LibInput` cho ô nhập text, search hoặc password; search có icon. Mỗi input cần label hoặc tên truy cập. Dùng `shared/components/LibTable/LibTable` cho bảng có cấu hình cột và dữ liệu theo kiểu generic; bảng cuộn ngang trên màn hình nhỏ và có trạng thái rỗng.
- Dùng `shared/components/Modal/Modal` cho hộp thoại, hỗ trợ Escape, backdrop và nhãn truy cập; animation mở zoom settle 0,8 giây. Dùng `ToastProvider` và `useToast()` cho thông báo dùng chung. Theo yêu cầu của người dùng, animation sidebar và modal vẫn chạy khi `prefers-reduced-motion` được bật; các chuyển động khác cần tôn trọng thiết lập này.
- Sidebar đóng/mở với hiệu ứng trượt 0,8 giây, có nút, trạng thái `aria-expanded` và hỗ trợ mobile.
- Tên mô tả ý nghĩa nghiệp vụ; tránh `data`, `utils`, `common` không có ngữ cảnh và viết tắt khó hiểu. Các export của feature phải rõ ràng; không dùng `any` để né lỗi kiểu.

## Quy tắc phát triển

- TypeScript: mô tả kiểu request/response theo hợp đồng API; xử lý dữ liệu không tin cậy ở biên. Không dùng entity backend trực tiếp như kiểu form nếu mục đích khác nhau.
- State cục bộ đặt gần nơi sử dụng; chỉ đưa lên feature hoặc app khi nhiều nơi thực sự cần. Dùng TanStack Query cho server state: `app/providers/queryClient.ts` cấu hình QueryClient; mỗi feature đặt API trong `api/`, query và mutation hooks trong `queries/`. Không tự động retry mutation ghi dữ liệu. Không mặc định cài state manager, router hay UI kit khi project chưa chọn.
- Frontend gọi `/api` qua Vite proxy development tới backend HTTP `localhost:5113`; cấu hình môi trường triển khai cần proxy tương ứng. `features/ai-chat/queries/useSendChatMessage.ts` là mẫu mutation; không đưa API key model vào frontend.
- Kiểu API được sinh từ OpenAPI backend bằng `npm run api:generate` khi backend Development đang chạy; không chỉnh `shared/api/generated/schema.d.ts` thủ công. Gọi API qua `shared/api/client.ts` và đặt query hook trong feature; dùng lại schema được sinh, xử lý loading/rỗng/lỗi.
- API và cấu hình nằm phía client chỉ chứa thông tin công khai. Biến Vite bắt đầu bằng `VITE_` đều có thể lộ; không đưa khóa AI hoặc secret lên frontend.
- Mỗi màn hình có trạng thái loading, rỗng, lỗi và thành công khi phù hợp; sử dụng label, bàn phím và thông báo lỗi dễ tiếp cận, bố cục responsive.
- Chat nhập kho: hỗ trợ hỏi lại thông tin thiếu; tải mẫu Excel và upload file; hiển thị lỗi theo sheet/dòng/cột, bản xem trước và xác nhận rõ ràng. Không coi phản hồi AI là xác nhận nhập kho thành công nếu backend chưa trả kết quả.
- Định dạng ngày/số và thông báo lỗi nhất quán; không tự suy đoán tồn kho hoặc dữ liệu thiếu. Kiểm tra lại quyền và nghiệp vụ do backend chịu trách nhiệm.
- Test đặt cạnh code dưới dạng `*.test.ts` / `*.test.tsx` hoặc theo cấu hình test được chọn. Ưu tiên kiểm thử hành vi có ý nghĩa; hiện project chưa cấu hình test runner.

## Định hướng giao diện

Thiết kế theo phong cách **Minimalism kết hợp Bento Grid**, trên nền **Light Mode** sạch và sáng, lấy cảm hứng từ sự tinh gọn, chính xác và rõ ràng của Linear/Vercel. Giao diện cần tạo cảm giác đáng tin cậy, tập trung vào hội thoại và tác vụ kho, đồng thời trình bày được nhiều năng lực của agent. Đây là định hướng thiết kế, không sao chép nguyên giao diện hoặc thương hiệu của sản phẩm khác.

### Ngôn ngữ thị giác

- Dùng nền trắng hoặc trắng ngà rất nhạt, bề mặt trắng, chữ gần đen và các sắc xám trung tính để tạo phân cấp. Chọn một màu nhấn tiết chế cho hành động chính, trạng thái được chọn và liên kết; không dùng nhiều màu cạnh tranh sự chú ý.
- Tạo chiều sâu chủ yếu bằng đường viền mảnh, tương phản nền nhẹ và khoảng trắng; dùng bóng đổ rất nhẹ khi thực sự cần phân tách. Bo góc vừa phải và nhất quán, tránh trang trí dư thừa, gradient mạnh hoặc hiệu ứng gây nhiễu.
- Typography sans-serif dễ đọc, phân cấp rõ giữa tiêu đề, nội dung và thông tin phụ. Dùng chữ đậm có chọn lọc; mã phiếu, SKU và số lượng cần dễ quét và căn chỉnh rõ.
- Áp dụng hệ thống spacing và design tokens dùng chung cho màu, chữ, viền, bán kính, khoảng cách và trạng thái. Không thêm thư viện UI hoặc font mới chỉ vì convention này; chọn sau khi có nhu cầu và thống nhất thiết kế.
- Icon đơn giản, nét nhất quán, luôn có nhãn hoặc tên truy cập rõ ràng; không phụ thuộc riêng vào màu sắc để truyền đạt trạng thái.

### Bố cục và Bento Grid

- Dùng app shell gọn với điều hướng rõ ràng đến tổng quan, sản phẩm, kho, phiếu và AI chat. Điều hướng chính cần dễ nhận biết trên desktop và thu gọn hợp lý trên màn hình nhỏ.
- Dùng Bento Grid cho dashboard và các khu vực giới thiệu năng lực: các ô có kích thước phù hợp mức độ quan trọng, lưới căn chỉnh nhất quán, nội dung ngắn và liên kết đến tác vụ cụ thể.
- Ưu tiên các ô có giá trị thực tế như tồn kho, phiếu gần đây, cảnh báo tồn thấp và tác vụ gợi ý cho agent. Tránh tạo thẻ chỉ để lấp chỗ trống hoặc dùng grid làm nội dung dài khó đọc.
- Trên mobile, chuyển grid về một cột hoặc số cột phù hợp, giữ thứ tự ưu tiên theo nội dung; không để nút, văn bản hoặc bảng bị che khuất.

### Hội thoại và tác vụ agent

- Chat là khu vực làm việc chính: ưu tiên không gian đọc, phân biệt rõ tin nhắn người dùng, phản hồi agent và kết quả từ hệ thống; giữ ô nhập và hành động đính kèm dễ tìm.
- Trình bày năng lực bằng các gợi ý ngắn, có thể chọn để bắt đầu như tra cứu tồn, xem phiếu, nhập qua chat và tải mẫu Excel. Gợi ý phải dẫn đến hành động rõ ràng và không che nội dung hội thoại.
- Hiển thị kết quả có cấu trúc: bảng hoặc thẻ nhỏ cho sản phẩm, tồn kho và phiếu; kèm mã bản ghi và đường dẫn đến chi tiết khi có. Thông báo trạng thái đang xử lý, hoàn tất hoặc lỗi bằng nội dung dễ hiểu.
- Với nhập kho, thể hiện rõ bước bổ sung thông tin, tải mẫu, upload, lỗi theo dòng/cột, bản xem trước và xác nhận. Nút xác nhận phải phân biệt với thao tác gửi tin nhắn; chỉ báo nhập thành công khi backend xác nhận.
- Giữ dữ liệu quan trọng dễ kiểm tra trước khi thực hiện: kho, sản phẩm, số lượng, đơn vị, nhà cung cấp hoặc nguồn nhập và các trường bắt buộc khác.

### Bảng dữ liệu và khả năng tiếp cận

- Bảng kho và phiếu ưu tiên dễ đọc: tiêu đề rõ, căn số lượng theo cột, khoảng cách hàng đủ thoáng, tìm kiếm/lọc dễ tìm và trạng thái có nhãn. Trên màn hình hẹp, cho phép cuộn ngang có kiểm soát hoặc chuyển sang bố cục phù hợp.
- Thiết kế đầy đủ các trạng thái rỗng, đang tải, lỗi, thành công, bị vô hiệu và focus; không dùng placeholder thay cho label. Đảm bảo tương phản phù hợp, thao tác được bằng bàn phím và có tên truy cập cho nút biểu tượng.
- Chuyển động ngắn, có mục đích và tôn trọng thiết lập giảm chuyển động của người dùng. Không để animation làm chậm việc đọc hoặc thao tác.
- Khi xây dựng giao diện, kiểm tra desktop và mobile cùng các nội dung thực tế dài/ngắn; không hi sinh độ rõ ràng và khả năng thao tác để giữ hình thức tối giản.

### Responsive và chuẩn bị cho ứng dụng mobile

- Thiết kế theo hướng mobile-first: xác định nội dung và tác vụ quan trọng trên màn hình nhỏ trước, sau đó mở rộng bố cục cho tablet và desktop. Dùng breakpoint theo nhu cầu nội dung, không cố định theo một dòng thiết bị; tránh kích thước và chiều cao cố định gây tràn.
- Trên mobile, thu gọn điều hướng thành menu hoặc thanh điều hướng phù hợp; giữ vùng chat, ô nhập, đính kèm file và nút xác nhận dễ tiếp cận. Tính đến vùng an toàn của thiết bị và bàn phím ảo; tránh thanh cố định che nội dung hoặc nút quan trọng.
- Bento Grid chuyển sang một cột khi không đủ chỗ; bảng có thể cuộn ngang hoặc chuyển thành danh sách thẻ mà vẫn giữ đầy đủ dữ liệu và thao tác. Modal và form cần vừa màn hình, cuộn được và không làm mất ngữ cảnh.
- Các vùng chạm cần đủ lớn, có khoảng cách, tương phản và trạng thái focus rõ ràng; không thiết kế hành động chỉ có thể dùng bằng hover. Kiểm tra nội dung dài, xoay màn hình, thu phóng và trạng thái bàn phím khi phù hợp.
- Tách quy tắc nghiệp vụ, kiểu dữ liệu, validation và xử lý API khỏi component trình bày; hạn chế phụ thuộc trực tiếp vào DOM hoặc browser API trong phần logic có thể tái sử dụng. Đặt các thao tác phụ thuộc nền tảng như chọn file, lưu trữ và điều hướng sau lớp adapter khi thật sự cần.
- Web responsive và ứng dụng mobile native là hai mục tiêu khác nhau: React DOM, CSS và API trình duyệt không mặc định chạy được trên React Native. Ưu tiên thiết kế hợp đồng API và logic độc lập nền tảng để sau này xem xét chia sẻ; chỉ thêm thư viện dùng chung khi triển khai thực tế.
- Khi kiểm tra giao diện, xem ít nhất màn hình điện thoại hẹp, tablet và desktop; thử luồng chat, upload Excel, xem lỗi và xác nhận phiếu bằng thao tác chạm hoặc giả lập phù hợp. Ghi rõ nếu chưa thể kiểm tra trên thiết bị thật.

## Kiểm tra trước khi hoàn tất

Phiên đăng nhập được kiểm tra qua `GET /api/auth/me` và TanStack Query; cookie phiên HttpOnly do backend quản lý, frontend không đọc hoặc lưu token trong localStorage. Phân biệt trạng thái đang kiểm tra, chưa đăng nhập, đã đăng nhập và lỗi kết nối.

Chạy `npm run lint` khi thay đổi web và kiểm tra TypeScript bằng `npm run typecheck:web` hoặc `npm run typecheck:mobile` cho project tương ứng; dùng `npm run typecheck:all` để kiểm tra cả hai. Lệnh `npm run typecheck` giữ tương thích với kiểm tra web. Không chạy build chỉ nhằm kiểm tra lỗi. Dùng `npm run dev` để chạy web và `npm run dev:mobile` để xem mobile trên trình duyệt. Vite của web đọc `.env.development.local` tại gốc `fe/`. Chạy test liên quan nếu đã có. Với thay đổi giao diện, kiểm tra các trạng thái chính và responsive. Không báo là đã kiểm tra những bước chưa chạy.

Danh mục nhóm món, size và tùy chọn thực đơn lấy từ `GET /api/menu/metadata`, kể cả khi chưa có món tham chiếu; dùng TanStack Query theo feature và làm mới cache `menu` sau thao tác ghi. `LibInput` hỗ trợ text, search, password, number và date; dùng `LibSelect` cho danh sách chọn, `LibChoice` cho checkbox/radio và `LibDateRangeModal` cho khoảng ngày. Thẻ HTML gốc được dùng bên trong chính các component Lib.

Ở báo cáo, tồn kho là trạng thái hiện tại; khoảng ngày lọc phiếu nhập và xuất theo ngày phiếu, không suy diễn doanh thu khi chưa có dữ liệu thanh toán. Ảnh riêng của món lấy qua API có xác thực, dùng `DrinkImage` và `LibImage`, dự phòng bằng ảnh nhóm nếu chưa có ảnh. Sau khi sửa ảnh hoặc món phải làm mới cache thực đơn. Giỏ bán hàng lưu qua API sau khi nhân viên xác nhận; khi hoàn thành đơn, nguyên liệu được trừ theo công thức đã cấu hình.

Cài đặt nội bộ quản lý tên, điện thoại, địa chỉ quán và ngưỡng tồn tối thiểu theo nguyên liệu. Dùng query theo feature, làm mới cache liên quan sau khi lưu; ngưỡng gửi kèm giá trị đã quan sát để backend phát hiện thay đổi đồng thời. Không lưu trạng thái phiên hoặc token trong localStorage.

Sửa thông tin nguyên liệu dùng API `details` để không ghi đè ngưỡng tồn; đổi đơn vị không tự quy đổi số liệu cũ. Sửa giá và phân loại thực đơn qua mutation trong feature menu, làm mới cache `menu` sau khi lưu và hiển thị lỗi trùng dữ liệu. Giá trong đơn đã tạo là giá được lưu tại thời điểm tạo đơn.

Tìm kiếm header dùng API theo quyền, debounce và cho phép đi tới bản ghi. Thông báo dùng query theo ID phiên, nhận tín hiệu WebSocket cùng origin rồi làm mới cache; tự kết nối lại và tải lại sau gián đoạn. Xóa cache tìm kiếm/thông báo khi đổi phiên, không lưu token ở frontend.

Nhập Excel gồm tải mẫu, kiểm tra file và xem trước, rồi tạo đợt nháp. Xác nhận đợt nhập là thao tác riêng để cập nhật tồn. API Excel kiểm tra quyền `inventory.write`; các file lỗi không tạo một phần đợt.
