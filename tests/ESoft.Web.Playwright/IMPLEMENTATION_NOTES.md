# Ghi chú triển khai Playwright cho ESoft.Web

Ngày thực hiện: 23/07/2026

## Mục tiêu

Tạo một project Playwright độc lập để kiểm thử end-to-end cho React project
`ESoft.Web`, không trộn dependencies E2E vào project frontend và không phụ
thuộc vào việc các backend service đang chạy.

## Các bước đã thực hiện

1. Kiểm tra cấu trúc solution và xác định frontend là `ESoft.Web`.
2. Đọc cấu hình Vite, các route, trang sản phẩm, giỏ hàng và checkout để chọn
   các luồng kiểm thử chính.
3. Tạo project Node.js riêng tại `tests/ESoft.Web.Playwright`.
4. Thêm cấu hình Playwright trong `playwright.config.ts`:
   - Test nằm trong thư mục `e2e`.
   - Chạy bằng Chromium với profile `Desktop Chrome`.
   - Tự khởi động Vite tại `http://127.0.0.1:4173`.
   - Có thể dùng biến `PLAYWRIGHT_BASE_URL` để test một môi trường đã deploy.
   - Lưu trace khi retry, screenshot khi lỗi và video của test lỗi.
   - Sinh HTML report nhưng không tự mở report sau khi test.
5. Tạo catalog fixture và mock các endpoint sau ở tầng browser:
   - `GET /api/v1/products`
   - `GET /api/v1/products/:id`
6. Viết ba test E2E:
   - Mở catalog và tìm kiếm sản phẩm.
   - Thêm sản phẩm vào giỏ hàng và tăng số lượng.
   - Kiểm tra validation của form checkout.
7. Thêm `.gitignore` riêng cho `node_modules`, report và test artifacts.
8. Cài dependencies, Chromium runtime và chạy toàn bộ test để kiểm chứng.

## Những gì đã cài

### NPM dependency

- `@playwright/test` phiên bản `1.61.1`.

Dependency được ghi lại trong `package.json` và `package-lock.json`. Cài lại bằng:

```powershell
npm install
```

### Browser runtime

Đã cài các runtime do Playwright quản lý:

- Chrome for Testing `149.0.7827.55`.
- Chrome Headless Shell `149.0.7827.55`.
- Playwright FFmpeg.
- Playwright Winldd.

Các browser binary được lưu trong cache Playwright của máy người dùng, không
được commit vào Git. Trên máy mới cần chạy:

```powershell
npm run install:browsers
```

## Lỗi và vướng mắc đã gặp

### 1. Thiếu Chromium runtime

Lần chạy đầu báo:

```text
browserType.launch: Executable doesn't exist
```

Nguyên nhân là package Playwright đã được cài nhưng browser binary chưa có.
Đã xử lý bằng:

```powershell
npm run install:browsers
```

### 2. Test giỏ hàng đếm sai số vị trí hiển thị tổng tiền

Test ban đầu kỳ vọng `$178.00` xuất hiện hai lần, nhưng giao diện hiển thị ở ba
vị trí: thành tiền sản phẩm, subtotal và total.

Đã xử lý bằng cách scope locator theo `article` của sản phẩm và `aside` của phần
order summary, thay vì đếm text trên toàn trang.

### 3. Không thể vào checkout khi giỏ hàng trống

Test ban đầu truy cập thẳng `/checkout`, nhưng ứng dụng chuyển người dùng về
trang giỏ hàng trống nên không tìm thấy nút `Validate and continue`.

Đã sửa test để thêm một sản phẩm vào giỏ trước khi mở checkout. Luồng test hiện
phù hợp với hành vi thực tế của ứng dụng.

### 4. Message validation ban đầu không khớp schema

Các chuỗi kỳ vọng ban đầu khác với message thật trong Zod schema.

Đã cập nhật test theo đúng các message:

- `Enter a valid email address`
- `Enter your full name`
- `Enter a complete shipping address`

### 5. HTML reporter có thể giữ lệnh test mở sau khi lỗi

HTML reporter mặc định có thể cố mở hoặc phục vụ report khi có test lỗi.

Đã cấu hình:

```ts
['html', { open: 'never' }]
```

Report vẫn được tạo nhưng lệnh test có thể kết thúc bình thường.

### 6. Tên thư mục ban đầu bị `.gitignore` gốc bỏ qua

Project ban đầu được đặt tên `ESoft.Web.E2E`. Solution có rule `*.e2e`, và Git
áp dụng rule không phân biệt hoa thường trên Windows nên bỏ qua toàn bộ thư mục.

Đã đổi tên project thành `ESoft.Web.Playwright`. Sau khi đổi tên,
`package-lock.json` và toàn bộ source của project được Git nhận diện bình thường.

### 7. Môi trường giới hạn làm Chromium bị treo

Khi chạy Chromium trong môi trường process sandbox, test có thể thực hiện được
một phần nhưng tiến trình không kết thúc ổn định. Chạy Playwright với quyền cho
phép browser và localhost hoạt động bên ngoài sandbox đã giải quyết vấn đề này.
Đây là giới hạn của môi trường kiểm chứng, không phải lỗi của test project.

## Kết quả kiểm chứng

Lệnh đã chạy:

```powershell
npm test
```

Kết quả cuối cùng:

```text
Running 3 tests using 3 workers
3 passed
```

## Các lệnh thường dùng

```powershell
# Chạy toàn bộ test
npm test

# Chạy và hiển thị browser
npm run test:headed

# Mở Playwright UI
npm run test:ui

# Mở HTML report gần nhất
npm run report
```

