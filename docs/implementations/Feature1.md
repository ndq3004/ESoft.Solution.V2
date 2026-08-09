# Feature 1 Implementation Notes — Product Catalog Management

## Trạng thái triển khai

**Code baseline:** Hoàn thành tại commit `4b93f20` (`Add unit tests for Product and API functionality`).

Feature 1 đưa `ESoft.Products` trở thành nguồn dữ liệu chính thức cho Product, Variant, SKU, Brand, Category, metadata hình ảnh, vòng đời sản phẩm và giá cơ sở theo thời gian. Phạm vi triển khai bao gồm domain, persistence, API quản trị và công khai, integration events, projection dữ liệu tồn kho, đồng bộ Search và bộ kiểm thử độc lập.

## Phạm vi đã hoàn thành

### 1. Product domain và quy tắc catalog

- Product lifecycle được chuẩn hóa theo luồng `Draft -> Published -> Unpublished -> Archived`; trạng thái `Archived` là trạng thái kết thúc.
- Product chỉ được publish khi thỏa toàn bộ điều kiện publishability và trả về đầy đủ validation violations khi dữ liệu chưa hợp lệ.
- Variant quản lý tổ hợp option, SKU toàn cục, metadata hình ảnh và lịch giá cơ sở.
- SKU được trim, chuyển thành chữ hoa, duy nhất không phân biệt hoa thường, bất biến và không được tái sử dụng.
- Product không có option definition có đúng một default Variant.
- Các khoảng hiệu lực giá không được chồng lấn; tiền tệ và thời điểm hiệu lực được biểu diễn rõ ràng.
- Brand và Category là các aggregate riêng thuộc quyền sở hữu của Products.

### 2. Durable persistence

- Thay `InMemoryProductRepository` bằng EF Core repository và `ProductsDbContext` do Products sở hữu.
- Bổ sung mapping và constraint cho Product, Variant, option, attribute, price period, image, Brand, Category, availability projection, audit và command receipt.
- Bổ sung optimistic concurrency cho mutation và command receipt để hỗ trợ idempotency khi tạo Product.
- Bổ sung các migration:
  - `InitialProductCatalog`
  - `AddProductAttributes`
  - `AddProductCommandReceipts`
- Seed catalog chỉ chạy ở Development khi được bật rõ ràng và có tính idempotent.
- Ứng dụng không tự động chạy migration khi startup.

### 3. API quản trị catalog

- Các endpoint quản trị nằm dưới `/api/v1/admin/catalog`.
- Endpoint yêu cầu policy `CatalogManage`, mặc định phù hợp với vai trò `Administrator`.
- Mutation dùng `If-Match` để kiểm soát optimistic concurrency.
- Tạo Product yêu cầu `Idempotency-Key`; retry cùng payload trả lại kết quả trước đó, còn reuse key với payload khác bị từ chối.
- Hỗ trợ quản lý Product, Variant, option/attribute, giá, hình ảnh, lifecycle, Brand và Category.
- Mỗi thay đổi ghi audit record và publish integration event trong cùng transaction boundary.

### 4. Public catalog API

- `GET /api/v2/products`: danh sách phân trang, filter được và nhận biết Variant.
- `GET /api/v2/products/{productId}`: chi tiết Product, options, galleries, giá hiện tại nullable và availability được projection từ Inventory.
- `GET /api/v2/products/{productId}/variants/{variantId}/quote`: giá cơ sở chính thức tại một thời điểm UTC.
- Public API chỉ trả Product đã publish và Variant đang active.
- Availability thiếu, quá cũ hoặc có timestamp tương lai được xem là `Unknown` và không sellable.
- `/api/v1/products` được giữ làm compatibility view theo default Variant, trả header deprecation và fail closed khi không có giá hiện tại.

### 5. Reliable integration events

- Bổ sung các versioned contract trong `ESoft.Contracts.Products.V1.Events`:
  - `ProductPublished`
  - `ProductChanged`
  - `ProductUnpublished`
  - `ProductArchived`
  - `VariantChanged`
  - `VariantBasePriceChanged`
- Products dùng MassTransit transactional outbox/inbox để lưu thay đổi catalog và outgoing message trong cùng database transaction.
- Message identity, correlation và aggregate/source version được giữ ổn định để consumer xử lý idempotent và đúng thứ tự.

### 6. Inventory availability projection

- Inventory tiếp tục là owner duy nhất của on-hand, reserved và available-to-sell quantity.
- Inventory phát `VariantAvailabilityChanged` sau reserve/release thành công và duy trì availability version trong persistence.
- Products chỉ consume event vào availability projection, không ghi hoặc truy vấn trực tiếp dữ liệu tồn kho.
- Event trùng hoặc cũ bị bỏ qua; checkout vẫn phải xác nhận lại tồn kho với Inventory.

### 7. Search synchronization

- Search consume `ProductPublished`, `ProductChanged`, `ProductUnpublished` và `ProductArchived`.
- Search projection áp dụng event theo version và xử lý duplicate/out-of-order message theo hướng idempotent.
- Search không đọc Products database và không trở thành catalog authority.
- Search index hiện vẫn in-memory; khi restart cần replay/rebuild từ ordered Product event stream.

### 8. AppHost và cấu hình chạy local

- AppHost `Core` profile cung cấp Products database và RabbitMQ; `Full` profile kết nối thêm Inventory và Search.
- Connection string và RabbitMQ credential được lấy từ environment variables, user secrets hoặc secret store, không hard-code trong source control.
- Có thể chạy Products độc lập sau khi apply migration.
- `CatalogAvailability:MaximumAge` giới hạn độ mới của availability projection trong khoảng từ 1 phút đến 1 giờ.

## Kiểm thử

Bộ `tests/ESoft.Feature1.Tests` có 103 test bao phủ:

- Product lifecycle, publishability, SKU, option combination, price, taxonomy và image invariants.
- EF mappings, uniqueness constraints, optimistic concurrency và command idempotency.
- Authorization, admin commands, V1/V2 public contracts và startup validation.
- Outbox atomicity, event mapping, duplicate/out-of-order consumers, Inventory availability và Search projection.
- Luồng end-to-end từ admin HTTP API qua Products, Inventory projection và Search.

### Kết quả xác minh ngày 2026-08-09

Lệnh:

```powershell
dotnet test tests\ESoft.Feature1.Tests\ESoft.Feature1.Tests.csproj --no-restore --verbosity minimal
```

Kết quả hiện tại: **102 passed, 1 failed, 0 skipped**. Test thất bại là `ProductCatalogEndToEndTests.AdministratorCatalogWorkflowReachesPublicInventoryAndSearchBoundaries`; assertion chờ message consumer tại dòng 176 thất bại. Khi chạy riêng test này, lỗi tái hiện ở assertion chờ `ProductPublished` consumer tại dòng 151. Điều này cho thấy phần chờ xử lý message bất đồng bộ trong smoke test chưa ổn định ở môi trường hiện tại; tài liệu không ghi nhận suite là green cho đến khi lỗi được xử lý và xác minh lại.

## Giới hạn và production gates

- Chưa xác minh reconnect/failover RabbitMQ thực tế hoặc chu trình broker delivery với SQL Server được provision; suite hiện dùng SQLite và in-memory transport.
- Cần chạy lại workflow với SQL Server và RabbitMQ của môi trường triển khai trước production release.
- Search index và removal-version tombstone hiện là in-memory, nên cần quy trình replay/rebuild sau restart.
- Feature 1 không bao gồm review/rating, promotion calculation, inventory write, full-text search, media binary storage, currency conversion hoặc multi-market price list.

## Tài liệu liên quan

- `docs/superpowers/specs/2026-08-01-product-catalog-management-design.md`
- `docs/superpowers/plans/2026-08-01-product-catalog-management.md`
- `docs/superpowers/specs/2026-08-01-product-variant-sku-wording-design.md`
- `docs/superpowers/plans/2026-08-01-product-variant-sku-wording.md`
- `README.md` — mục Product catalog management
