# Yêu cầu nâng cấp nền tảng thương mại điện tử

## Mục đích

Tài liệu này xác định mười tính năng có mức độ ưu tiên cao nhất nhằm phát triển ESoft thành một nền tảng thương mại điện tử hoàn chỉnh. Các yêu cầu được xây dựng dựa trên những service hiện có về khách hàng, đơn hàng, tồn kho, thanh toán, vận chuyển, thông báo và quy trình saga.

## Trạng thái tài liệu và thuật ngữ

Đây là baseline về nghiệp vụ và giải pháp cho việc nâng cấp nền tảng thương mại điện tử. Tính năng được đánh dấu **Đã scaffold nền tảng** đã có ranh giới assembly cần thiết và API có thể chạy, nhưng chưa sẵn sàng cho production. **Đã triển khai một phần** nghĩa là workflow hiện tại mới đáp ứng một phần yêu cầu. **Đã lên kế hoạch** nghĩa là chưa bắt đầu triển khai. Một tính năng chỉ được xem là hoàn thành khi đáp ứng toàn bộ tiêu chí chấp nhận cùng các yêu cầu tiên quyết và phi chức năng có liên quan trong tài liệu này.

## Các tính năng tiên quyết

Các tính năng nền tảng dưới đây phải được hoàn thành trước, hoặc được thực hiện như phần công việc hỗ trợ đầu tiên cho các tính năng thương mại điện tử được đánh số phía dưới. Đây là các điều kiện tiên quyết thay vì những epic trực tiếp phục vụ khách hàng: mỗi tính năng cung cấp năng lực dùng chung mà nhiều tính năng được đánh số phụ thuộc vào.

### P1. Ranh giới service và contract có version

**Phạm vi:** Xác định service có thẩm quyền và chủ sở hữu dữ liệu đối với khách hàng, identity, catalog, tồn kho, giỏ hàng, đơn hàng, pricing/promotion, thanh toán, vận chuyển và thông báo. Thay thế các endpoint mẫu và trùng lặp bằng một API surface nhất quán, các HTTP/message contract có version, identifier dùng chung, validation và error response được chuẩn hóa, cùng các quy tắc tương thích được lập tài liệu. Cung cấp một entry point đã được cấu hình cho ứng dụng web, bao gồm routing và chính sách CORS.

**Hoàn thành khi:** Mỗi tính năng được đánh số đều có data owner được chỉ định; ứng dụng web có thể truy cập các service cần thiết thông qua contract đã được lập tài liệu; có thể thay đổi contract mà không âm thầm làm hỏng các consumer hiện tại; và các endpoint Weather Forecast/demo payment không thuộc production API surface.

### P2. Persistent storage và vòng đời dữ liệu

**Phạm vi:** Thay thế các in-memory repository dành cho đơn hàng, inventory reservation, thanh toán và vận chuyển bằng persistent storage do từng service sở hữu. Bổ sung schema migration, unique constraint và concurrency constraint, transaction boundary, UTC timestamp, bản ghi lịch sử trạng thái, hướng dẫn backup/restore, quy tắc data retention và seed data cục bộ có thể khởi tạo lặp lại. Lưu snapshot của từng order line, bao gồm product/variant ID, SKU, tên hiển thị, số lượng, đơn giá, currency, chiết khấu, thuế và tổng tiền, để đơn hàng trong quá khứ không thay đổi khi dữ liệu catalog thay đổi.

**Hoàn thành khi:** Việc restart bất kỳ service nào không làm mất dữ liệu nghiệp vụ; migration có thể tạo mới hoặc nâng cấp một môi trường sạch; các cập nhật tồn kho và đơn hàng đồng thời không thể gây overselling hoặc làm sai lệch trạng thái; và có thể tái dựng đơn hàng từ snapshot đã lưu mà không cần gọi catalog hiện tại.

### P3. Nền tảng identity, authentication và authorization

**Phạm vi:** Lựa chọn và tích hợp identity provider sử dụng cơ chế authentication dựa trên tiêu chuẩn. Thiết lập role hoặc policy cho khách hàng, administrator, support, fulfillment và reporting; bảo vệ API và các thao tác quản trị được kích hoạt bằng message; truyền customer identity ổn định cùng correlation context; đồng thời xác định cách xử lý an toàn đối với secret, token, password recovery và PII (thông tin nhận dạng cá nhân). Anonymous access phải được giới hạn rõ ràng cho public catalog và các thao tác trong guest session.

**Hoàn thành khi:** Theo mặc định, API từ chối các thao tác unauthenticated hoặc unauthorized; dữ liệu khách hàng được scope theo khách hàng đang đăng nhập; thao tác quản trị yêu cầu policy phù hợp; secret được cung cấp bên ngoài source-controlled settings; và automated authorization test bao phủ các role chính.

### P4. Reliable messaging và quy trình thương mại có tính idempotent

**Phạm vi:** Làm cho luồng saga RabbitMQ/Redis an toàn trong production bằng transactional outbox/inbox, idempotent consumer, message ID ổn định, retry với backoff, timeout, dead-letter handling, kiểm tra và replay poison message, cùng các compensation rule rõ ràng. Bổ sung idempotency key cho việc submit order, charge/refund payment, reserve/release inventory và các command khác có thể được hệ thống bên ngoài retry. Xác định cơ chế reconciliation cho các workflow bị bỏ lại ở trạng thái không xác định hoặc chỉ hoàn thành một phần.

**Hoàn thành khi:** Việc redeliver bất kỳ command hoặc event nào không tạo ra đơn hàng, khoản charge, refund, reservation hoặc shipment trùng lặp; database commit không thể âm thầm làm mất event liên quan; message lỗi có thể được quan sát và khôi phục; và automated test bao phủ các luồng thành công, retry, timeout, duplicate delivery và compensation.

### P5. Các primitive chuẩn cho product, inventory, money và pricing

**Phạm vi:** Thiết lập product/variant ID chuẩn, quy tắc SKU, inventory unit và reservation state, cùng immutable money value chứa amount và ISO currency. Xác định decimal precision và rounding rule, dữ liệu đầu vào cho thuế và vận chuyển, thời điểm giá có hiệu lực, cũng như source of truth quyết định khả năng bán và giá bán. Client có thể hiển thị giá ước tính nhưng không bao giờ được cung cấp authoritative price hoặc payable total; server phải tính toán và lưu snapshot của mọi tổng tiền từ dữ liệu đáng tin cậy về catalog, inventory, pricing, promotion, tax và shipping.

**Hoàn thành khi:** Orders API không tin cậy unit price hoặc total do client cung cấp; inventory được reserve cho một variant/SKU cụ thể với concurrency protection; mọi phép tính tiền tệ đều sử dụng currency tường minh và rounding rule đã được lập tài liệu; và cùng một bộ input tạo ra tổng tiền giống nhau cho cart, checkout, order, payment và refund.

### P6. Baseline về vận hành, bảo mật và delivery

**Phạm vi:** Chuẩn hóa các phiên bản .NET và package được hỗ trợ, đồng thời xử lý các dependency vulnerability mức độ nghiêm trọng cao đã biết. Bổ sung centralized exception handling, structured logging kèm correlation/order/customer ID, health/readiness check cho database và broker, distributed tracing và metrics, audit event đối với thay đổi đặc quyền và tài chính, rate limiting, input limit, security header và configuration theo environment. Cung cấp automated pipeline cho build, unit test, integration test, contract test và end-to-end smoke test, cùng một local environment có thể tái tạo cho mọi dependency cần thiết.

**Hoàn thành khi:** Một clean checkout có thể build và test trong pipeline; các service đã deploy cung cấp readiness và diagnostics hữu ích mà không làm lộ dữ liệu nhạy cảm; operator có thể trace đơn hàng xuyên suốt các service cũng như xác định/replay workflow bị lỗi; các thay đổi đặc quyền và tài chính có audit trail; và dependency/security check không còn phát hiện mức độ nghiêm trọng cao chưa được xử lý.

### P7. Service Defaults tương thích Aspire với developer AppHost tùy chọn

**Phạm vi:** Xây dựng shared library `ESoft.ServiceDefaults` áp dụng các convention phù hợp của .NET Aspire cho OpenTelemetry, health endpoint, service discovery và giao tiếp HTTP bền vững giữa các service mà không bắt buộc Aspire AppHost. Cung cấp `ESoft.AppHost` chỉ như developer tooling tùy chọn cho local, gồm profile Core gọn nhẹ và profile Full chủ động bật để orchestration toàn bộ service cùng local infrastructure. Mỗi service vẫn phải chạy độc lập từ CLI, IDE, test, Docker Compose, CI và production orchestrator được lựa chọn. Giữ các hành vi dành riêng cho API như Problem Details, security header, audit abstraction và authorization helper trong `Esoft.Core`; chuyển observability, health, discovery và HTTP resilience ở cấp host sang Service Defaults. Áp dụng timeout, bounded retry với backoff, circuit breaker, connection lifetime và telemetry policy chuẩn thông qua `Microsoft.Extensions.Http.Resilience`/Polly; các thao tác tài chính hoặc thay đổi state phải dùng rule nghiêm ngặt dựa trên idempotency. Sửa HTTP pipeline để request đã authenticated được rate limit theo stable customer identity, còn anonymous request được rate limit theo client IP.

**Hoàn thành khi:** Chỉ developer-only AppHost project được reference Aspire hosting package; không production project nào cần AppHost để khởi động; mọi executable service áp dụng shared defaults nhưng vẫn chạy độc lập; AppHost có thể chạy profile Core và wire dynamic endpoint, còn profile Full có thể model toàn bộ service và local dependency mà không âm thầm chạy EF migration; service endpoint có thể được cung cấp bằng configuration thông thường hoặc discovery provider; outgoing HTTP call có hành vi timeout/retry/circuit breaker quan sát được mà không retry mù quáng unsafe operation; rate limiting chạy sau authentication và trước authorization để quota của từng customer được tách biệt trong khi anonymous quota vẫn theo IP; health và telemetry vẫn tương thích P6; và automated test bao phủ independent startup, service resolution, trace propagation, retry/timeout/circuit-breaker behavior, customer/IP quota isolation cùng phản hồi `429 Too Many Requests`.

### P8. Thử nghiệm có điều kiện về distributed database và sharding

**Trạng thái:** Được lên kế hoạch cho giai đoạn sau, khi một số tính năng phục vụ khách hàng đã vận hành với dữ liệu và lưu lượng mang tính đại diện. P8 không phải điều kiện tiên quyết cho các feature release ban đầu và không được triển khai chỉ để dự phòng cho mức tải giả định.

**Phạm vi:** Chọn chính xác một database thuộc quyền sở hữu của một service làm ứng viên distributed database/sharding đầu tiên, dựa trên bằng chứng đo lường về tốc độ tăng dung lượng, write/read throughput, latency, hotspot, availability, tenancy và data locality. Phải lập tài liệu giải thích vì sao vertical scaling, indexing, caching, read replica, archival và table partitioning không còn đủ trước khi áp dụng application-level sharding. Xác định shard key ổn định và chiến lược global identifier; shard routing và discovery; quyền sở hữu cross-shard query; ranh giới transaction, uniqueness, referential integrity, outbox/inbox, reporting và reconciliation; quy tắc schema migration và backward compatibility khi các shard tạm thời chạy schema version khác nhau; cơ chế provision shard, rebalance, split/merge, backup/restore, disaster recovery, observability và capacity threshold. Routing và persistence abstraction chỉ được xây dựng bên trong service được chọn, không làm lộ physical shard location qua domain hoặc public contract. Cung cấp kế hoạch online migration từ database đơn hiện tại bằng backfill có kiểm chứng kết hợp change capture hoặc một chiến lược cutover được kiểm soát rõ ràng khác, kèm rollback và data-integrity verification. Các service khác tiếp tục truy cập service được chọn qua API/event có version và không bao giờ query trực tiếp các shard của service đó.

**Hoàn thành khi:** Service được chọn và shard key được chứng minh bằng dữ liệu production-like; automated test chứng minh deterministic routing, global ID uniqueness, shard isolation, idempotency, hành vi transaction boundary, mixed-version schema compatibility, giới hạn cross-shard query, rebalance/cutover, failure recovery và rollback; load/failure test chứng minh sharding đạt capacity và availability target đã lập tài liệu mà không tạo hotspot hoặc fan-out không thể chấp nhận; operator có thể xác định shard ownership, health, lag, capacity và migration bị lỗi; bài diễn tập backup/restore và disaster recovery bao phủ từng shard cùng routing metadata; và có thể disable hoặc rollback pilot mà không phá external contract hay làm sai lệch dữ liệu.

### Trình tự tiên quyết được khuyến nghị

1. Hoàn thành P1 và các phần dùng chung của P5 để thống nhất ownership, identifier, contract và calculation rule.
2. Triển khai P2 và P3 để các tính năng tiếp theo có persistent data và access control ngay từ release đầu tiên.
3. Triển khai P4 trước khi kết nối checkout với các workflow inventory, payment và shipping thực tế.
4. Thiết lập P6 song song với P1-P4 và yêu cầu hoàn thành trước production release.
5. Thiết lập P7 sau P6 để hợp nhất host-level defaults và resilient service communication; P7 là yêu cầu bắt buộc trước production release, còn AppHost chỉ là local developer tooling tùy chọn.
6. Chỉ đánh giá lại P8 sau khi đã có các feature, data volume và phép đo production-like load mang tính đại diện. Chỉ triển khai cho một service được chọn khi capacity hoặc availability threshold đã lập tài liệu chứng minh cần sharding.

Tính năng 1 có thể bắt đầu sau khi P1 và các phần product/variant của P5 được thống nhất. Sau đó, các tính năng 2, 3 và 5 có thể được triển khai dựa trên catalog và identity contract ổn định. Các tính năng 4, 6 và 9 yêu cầu hoàn thành P2-P5 vì chúng xử lý inventory và money. Các tính năng 7, 8 và 10 yêu cầu P2, P3 cùng những phần audit/observability có liên quan của P6. P7 chuẩn hóa runtime integration và resilience cho mọi tính năng, đồng thời phải hoàn thành trước production release. P8 là sáng kiến scale có điều kiện ở giai đoạn sau và phải được kích hoạt bởi bằng chứng thay vì được xem là điều kiện tiên quyết tự động.

## Quyền sở hữu service và trạng thái triển khai hiện tại

| Năng lực | Chủ sở hữu có thẩm quyền | Service hỗ trợ | Trạng thái hiện tại |
| --- | --- | --- | --- |
| Danh mục sản phẩm | `ESoft.Products` | Inventory, Search | Đã lên kế hoạch; Products API hiện tại mới là template |
| Khám phá sản phẩm | Read model `ESoft.Search` | Products, Inventory | Đã scaffold nền tảng với in-memory index |
| Giỏ hàng | `ESoft.Cart` | Products, Inventory, Promotions, Identity | Đã scaffold nền tảng với in-memory repository |
| Xác thực và thông tin đăng nhập | `ESoft.Identity` | CRM | Đã scaffold nền tảng; chưa triển khai phát hành token và thực thi policy |
| Hồ sơ và địa chỉ khách hàng | `ESoft.CRM` | Identity | Đã triển khai một phần; cần mở rộng hồ sơ |
| Khuyến mãi và coupon | `ESoft.Promotions` | Cart, Orders | Đã scaffold nền tảng với giảm giá phần trăm và số tiền cố định cơ bản |
| Checkout và điều phối đơn hàng | `ESoft.Orders` | Cart, Promotions, Inventory, Payments, Shipping | Đã triển khai một phần thông qua Order Saga |
| Thông báo | `ESoft.Notifications` | Tất cả service phát sinh event | Đã scaffold nền tảng với development sender |
| Đánh giá và danh sách yêu thích | Products và CRM tương ứng | Orders, Notifications | Đã lên kế hoạch |
| Báo cáo và quản trị | Reporting read model, sẽ xác định | Tất cả commerce service | Đã lên kế hoạch |

Service được chỉ định là chủ sở hữu có thẩm quyền sẽ kiểm soát thao tác ghi và bản ghi chuẩn cho năng lực tương ứng. Service hỗ trợ phải sử dụng API hoặc event có version và không được ghi trực tiếp vào data store của service khác.

## 1. Quản lý danh mục sản phẩm

**Tiêu đề:** Quản lý danh mục sản phẩm

**Mô tả:** Nền tảng phải cung cấp một danh mục tập trung, nơi quản trị viên được ủy quyền có thể tạo, cập nhật, xuất bản, ngừng xuất bản và phân loại sản phẩm. Mỗi sản phẩm phải hỗ trợ SKU duy nhất, tên, mô tả, danh mục, thương hiệu, giá, hình ảnh, thuộc tính, biến thể, trạng thái tồn kho và trạng thái hoạt động. Khách hàng chỉ được nhìn thấy các sản phẩm và biến thể đang hoạt động và có thể bán.

**Chủ sở hữu:** `ESoft.Products`  
**Ưu tiên:** P0 - Bắt buộc  
**Trạng thái hiện tại:** Đã lên kế hoạch

**Tiêu chí chấp nhận:**

- Quản trị viên catalog được ủy quyền có thể tạo và cập nhật sản phẩm, biến thể với cơ chế kiểm tra SKU duy nhất.
- Quy tắc xuất bản ngăn sản phẩm thiếu hoặc không hợp lệ xuất hiện với khách hàng.
- Public catalog chỉ trả về sản phẩm đang hoạt động, có thể bán và cung cấp giá cùng tình trạng khả dụng từ nguồn có thẩm quyền.
- Thay đổi catalog phát hành event có version để Search và các read model khác cập nhật theo cách idempotent.

## 2. Tìm kiếm, lọc và sắp xếp sản phẩm

**Tiêu đề:** Tìm kiếm, lọc và sắp xếp sản phẩm

**Mô tả:** Khách hàng phải có thể tìm kiếm sản phẩm theo từ khóa và duyệt sản phẩm theo danh mục. Kết quả tìm kiếm phải hỗ trợ lọc theo các thuộc tính liên quan như danh mục, thương hiệu, khoảng giá, xếp hạng, thuộc tính và tình trạng còn hàng. Khách hàng cũng phải có thể sắp xếp kết quả theo mức độ liên quan, giá, độ phổ biến, xếp hạng và thời điểm ra mắt mới nhất. Hệ thống phải cung cấp phản hồi rõ ràng khi không có sản phẩm nào phù hợp với các tiêu chí đã chọn.

**Chủ sở hữu:** `ESoft.Search`  
**Ưu tiên:** P1 - Cao  
**Trạng thái hiện tại:** Đã scaffold nền tảng

**Tiêu chí chấp nhận:**

- Search tiếp nhận thay đổi sản phẩm nhưng không trở thành nguồn dữ liệu catalog có thẩm quyền độc lập.
- Có thể kết hợp và phân trang các bộ lọc từ khóa, danh mục, thương hiệu, giá, xếp hạng, thuộc tính và tình trạng còn hàng.
- Sắp xếp hỗ trợ mức độ liên quan, giá, độ phổ biến, xếp hạng và sản phẩm mới nhất với kết quả xác định.
- Search đáp ứng mục tiêu hiệu năng đã lập tài liệu và có thể khôi phục index từ product event có thẩm quyền hoặc full rebuild.

## 3. Giỏ hàng

**Tiêu đề:** Giỏ hàng được lưu trữ lâu dài

**Mô tả:** Khách hàng phải có thể thêm sản phẩm và biến thể vào giỏ hàng, thay đổi số lượng, xóa sản phẩm và xem tổng tiền tạm tính trước khi thanh toán. Hệ thống phải xác thực giá hiện tại, trạng thái sản phẩm và lượng tồn kho khả dụng mỗi khi giỏ hàng được cập nhật hoặc truy xuất. Giỏ hàng của khách hàng đã đăng nhập phải được duy trì xuyên suốt các phiên và thiết bị; trong khi giỏ hàng của khách vãng lai được duy trì trong phiên mua sắm hiện tại và được hợp nhất với giỏ hàng đã lưu của khách hàng sau khi đăng nhập.

**Chủ sở hữu:** `ESoft.Cart`  
**Ưu tiên:** P0 - Bắt buộc  
**Trạng thái hiện tại:** Đã scaffold nền tảng

**Tiêu chí chấp nhận:**

- Khách vãng lai và khách đã đăng nhập có thể thêm, cập nhật và xóa cart line theo từng variant cụ thể.
- Server lấy giá hiện tại và khả năng bán từ service đáng tin cậy, không tin unit price do client cung cấp.
- Giỏ hàng đã đăng nhập không bị mất khi restart service, sử dụng được trên nhiều thiết bị; guest cart được hợp nhất theo quy tắc xác định sau khi đăng nhập.
- Cart response chỉ rõ thay đổi về giá, tồn kho hoặc trạng thái sản phẩm và tính tổng tiền theo money rule dùng chung.

## 4. Thanh toán an toàn

**Tiêu đề:** Quy trình thanh toán nhiều bước an toàn

**Mô tả:** Nền tảng phải cung cấp quy trình thanh toán cho phép nhập hoặc chọn thông tin liên hệ của khách hàng, địa chỉ giao hàng, địa chỉ thanh toán, phương thức vận chuyển và phương thức thanh toán trước khi xác nhận đơn hàng cuối cùng. Hệ thống phải hiển thị bản tóm tắt đơn hàng gồm giá từng mặt hàng, chiết khấu, phí vận chuyển, thuế và tổng số tiền cuối cùng phải trả. Trước khi gửi đơn hàng, hệ thống phải xác thực lại tồn kho và giá, đồng thời ngăn chặn đơn hàng trùng lặp do gửi yêu cầu nhiều lần.

**Chủ sở hữu:** `ESoft.Orders`  
**Ưu tiên:** P0 - Bắt buộc  
**Trạng thái hiện tại:** Đã triển khai một phần thông qua Order Saga

**Tiêu chí chấp nhận:**

- Checkout trả về bản tổng hợp do server tính, gồm currency, line total, discount, tax, shipping và final total.
- Việc submit order xác thực lại cart, price, promotion, inventory, địa chỉ, lựa chọn vận chuyển và phương thức thanh toán.
- Việc sử dụng lại idempotency key không thể tạo đơn hàng, charge, reservation hoặc shipment trùng lặp.
- Submit thành công tạo immutable order snapshot và khởi động Saga đáng tin cậy; workflow thất bại tuân theo compensation rule đã lập tài liệu.

## 5. Tài khoản khách hàng và sổ địa chỉ

**Tiêu đề:** Quản lý tài khoản và hồ sơ khách hàng

**Mô tả:** Khách hàng phải có thể đăng ký, đăng nhập, đăng xuất, khôi phục quyền truy cập và quản lý hồ sơ của mình một cách an toàn. Một tài khoản khách hàng phải hỗ trợ nhiều địa chỉ giao hàng và thanh toán đã lưu, với một địa chỉ mặc định cho mỗi loại. Khách hàng phải có thể xem lịch sử đơn hàng và các tùy chọn đã lưu. Thông tin nhận dạng cá nhân và thông tin xác thực phải được bảo vệ bằng các biện pháp xác thực, phân quyền, kiểm tra dữ liệu và mã hóa thích hợp.

**Chủ sở hữu:** `ESoft.Identity` đối với credential và quyền truy cập; `ESoft.CRM` đối với hồ sơ và địa chỉ  
**Ưu tiên:** P0 - Bắt buộc  
**Trạng thái hiện tại:** Đã scaffold nền tảng cho đăng ký và kiểm tra credential; phần hồ sơ mới triển khai một phần

**Tiêu chí chấp nhận:**

- Khách hàng có thể đăng ký, xác thực, đăng xuất và khôi phục tài khoản an toàn thông qua identity provider đã chọn.
- API xác thực access token dựa trên tiêu chuẩn và thực thi policy cho khách hàng và quản trị viên.
- Khách hàng có thể quản lý nhiều địa chỉ đã được kiểm tra và chọn một địa chỉ giao hàng, thanh toán mặc định.
- Password hash, token, secret và dữ liệu cá nhân không bao giờ xuất hiện trong API response hoặc log.

## 6. Khuyến mãi, phiếu giảm giá và quy tắc định giá

**Tiêu đề:** Quản lý khuyến mãi và giảm giá

**Mô tả:** Quản trị viên được ủy quyền phải có thể cấu hình giảm giá theo phần trăm, giảm một số tiền cố định, khuyến mãi theo sản phẩm hoặc danh mục, quy tắc giá trị đơn hàng tối thiểu, ưu đãi miễn phí vận chuyển và mã giảm giá. Mỗi chương trình khuyến mãi phải hỗ trợ thời gian hoạt động, điều kiện đủ tiêu chuẩn, giới hạn sử dụng và quy tắc kết hợp. Nền tảng phải xác thực các khoản giảm giá trong quá trình tính toán giỏ hàng và thanh toán, hiển thị số tiền tiết kiệm cho khách hàng, đồng thời ngăn áp dụng các khuyến mãi đã hết hạn, không đủ điều kiện hoặc vượt quá số lần sử dụng.

**Chủ sở hữu:** `ESoft.Promotions`  
**Ưu tiên:** P1 - Cao  
**Trạng thái hiện tại:** Đã scaffold nền tảng cho giảm giá phần trăm và số tiền cố định cơ bản

**Tiêu chí chấp nhận:**

- Người dùng được ủy quyền có thể tạo, kích hoạt, vô hiệu hóa và audit tất cả loại promotion cùng eligibility rule được hỗ trợ.
- Cart và Orders nhận cùng kết quả cho cùng input promotion có version và cùng thời điểm tính toán.
- Expiration, usage limit, customer eligibility, product eligibility và combination rule được thực thi atomically.
- Orders lưu immutable snapshot của từng promotion được áp dụng và tác động tiền tệ của promotion đó.

## 7. Danh sách yêu thích và sản phẩm đã lưu

**Tiêu đề:** Danh sách yêu thích của khách hàng

**Mô tả:** Khách hàng đã đăng nhập phải có thể lưu sản phẩm vào một hoặc nhiều danh sách yêu thích, xóa sản phẩm đã lưu và chuyển sản phẩm còn khả dụng từ danh sách yêu thích sang giỏ hàng. Các mục trong danh sách yêu thích phải được duy trì xuyên suốt các phiên và thiết bị. Nền tảng phải hiển thị giá và tình trạng khả dụng hiện tại của sản phẩm đã lưu, đồng thời có thể thông báo cho khách hàng khi sản phẩm có hàng trở lại hoặc giảm giá, tùy thuộc vào tùy chọn nhận thông tin của khách hàng.

**Chủ sở hữu:** `ESoft.CRM`  
**Ưu tiên:** P2 - Trung bình  
**Trạng thái hiện tại:** Đã lên kế hoạch

**Tiêu chí chấp nhận:**

- Khách hàng đã đăng nhập có thể tạo wishlist, thêm hoặc xóa sản phẩm mà không truy cập dữ liệu của khách hàng khác.
- Chuyển sản phẩm sang Cart sử dụng variant, giá và tình trạng khả dụng hiện tại, đồng thời thông báo rõ sản phẩm không còn khả dụng.
- Dữ liệu wishlist được lưu bền vững xuyên suốt các phiên và thiết bị.
- Thông báo giảm giá và có hàng trở lại chỉ được gửi khi khách hàng đã opt in.

## 8. Xếp hạng và đánh giá

**Tiêu đề:** Xếp hạng và đánh giá sản phẩm từ người mua đã xác minh

**Mô tả:** Khách hàng phải có thể gửi điểm xếp hạng và bài đánh giá bằng văn bản cho các sản phẩm họ đã mua sau khi đơn hàng đạt trạng thái đủ điều kiện. Trang sản phẩm phải hiển thị điểm xếp hạng trung bình, phân bố xếp hạng và các bài đánh giá đã được phê duyệt. Quản trị viên được ủy quyền phải có thể kiểm duyệt đánh giá, và khách hàng phải có thể báo cáo nội dung không phù hợp. Hệ thống phải ngăn việc gửi đánh giá trùng lặp cho cùng một sản phẩm đã mua, trừ khi cho phép chỉnh sửa đánh giá.

**Chủ sở hữu:** Review module thuộc `ESoft.Products`  
**Ưu tiên:** P2 - Trung bình  
**Trạng thái hiện tại:** Đã lên kế hoạch

**Tiêu chí chấp nhận:**

- Chỉ khách hàng đã xác thực và có giao dịch mua hoàn thành đủ điều kiện mới được đánh giá sản phẩm đã mua đó.
- Quy tắc duy nhất đã cấu hình ngăn review trùng lặp nhưng vẫn cho phép chỉnh sửa có kiểm soát khi được phép.
- Thao tác kiểm duyệt và báo cáo được phân quyền, ghi timestamp và có thể audit.
- Rating summary của sản phẩm được tính lại nhất quán từ các review đã phê duyệt.

## 9. Theo dõi, hủy và trả hàng

**Tiêu đề:** Quản lý đơn hàng sau mua

**Mô tả:** Khách hàng phải có thể xem chi tiết đơn hàng và một dòng thời gian trạng thái rõ ràng từ lúc đặt hàng, thanh toán, xử lý đơn, gửi hàng, giao hàng cho đến hủy đơn, trả hàng và hoàn tiền. Các đơn hàng hoặc mặt hàng trong đơn đủ điều kiện phải hỗ trợ hủy trước khi xử lý giao hàng và yêu cầu trả hàng trong khoảng thời gian có thể cấu hình. Hệ thống phải phối hợp việc giải phóng tồn kho, hoàn tiền, cập nhật vận chuyển và gửi thông báo cho khách hàng, đồng thời duy trì lịch sử kiểm toán đầy đủ cho mọi thay đổi trạng thái.

**Chủ sở hữu:** `ESoft.Orders`  
**Ưu tiên:** P1 - Cao  
**Trạng thái hiện tại:** Đã triển khai một phần cho Saga processing và compensation khi shipping thất bại

**Tiêu chí chấp nhận:**

- Khách hàng chỉ truy xuất được đơn hàng của chính mình và xem lịch sử trạng thái theo thứ tự, có timestamp.
- Điều kiện hủy và trả hàng được tính từ rule có thể cấu hình cùng trạng thái fulfillment hiện tại.
- Yêu cầu hủy và trả hàng được chấp nhận sẽ kích hoạt workflow idempotent cho inventory, payment, shipping và notification.
- Mọi state transition, quyết định, lỗi, retry, compensation và thao tác override của quản trị viên đều có thể audit.

## 10. Quản trị, báo cáo và cảnh báo

**Tiêu đề:** Bảng điều khiển quản trị thương mại điện tử

**Mô tả:** Người dùng nghiệp vụ được ủy quyền phải có bảng điều khiển để theo dõi doanh số, đơn hàng, doanh thu, hoàn tiền, lỗi thanh toán, hiệu suất xử lý đơn, sản phẩm bán chạy nhất, sản phẩm sắp hết hàng và hoạt động của khách hàng. Báo cáo phải hỗ trợ bộ lọc theo ngày và trạng thái, đồng thời cho phép xuất sang định dạng phổ biến như CSV. Hệ thống phải tạo cảnh báo có thể hành động đối với tồn kho thấp, thanh toán thất bại, bước saga thất bại, giao hàng chậm và hoạt động đơn hàng bất thường, với quyền truy cập được kiểm soát theo vai trò quản trị.

**Chủ sở hữu:** Reporting read model và administration API, sẽ được xác định trong P1  
**Ưu tiên:** P2 - Trung bình  
**Trạng thái hiện tại:** Đã lên kế hoạch

**Tiêu chí chấp nhận:**

- Role được ủy quyền chỉ thấy dashboard, report và operation được policy cho phép.
- Metric được tạo từ event source đã lập tài liệu và hiển thị độ mới của dữ liệu cùng reporting timezone.
- Filter và CSV export tạo tổng tiền nhất quán với cùng input, đồng thời chống spreadsheet formula injection.
- Operational alert chứa đủ correlation context để điều tra payment, Saga, inventory và shipment bị lỗi mà không làm lộ dữ liệu nhạy cảm.

## Yêu cầu tích hợp

### INT-1. API contract và event contract

Mọi synchronous API và asynchronous message phải có version và được lập tài liệu. Breaking change phải có giai đoạn migration được hỗ trợ. Request phải mang correlation ID và command có thể retry phải mang idempotency ID. Shared contract có thể định nghĩa transport shape, nhưng không được chia sẻ domain model do từng service sở hữu qua ranh giới service.

### INT-2. Luồng giỏ hàng và checkout

Cart phải lấy dữ liệu catalog và pricing có thẩm quyền từ Products, đồng thời lấy kết quả promotion từ Promotions. Tại checkout, Orders phải yêu cầu hoặc nhận cart snapshot đã được xác thực, kiểm tra lại khả năng bán và inventory, tính final total và lưu immutable order snapshot trước khi khởi động Order Saga. Chỉ được xóa giỏ hàng sau khi việc submit order đã được chấp nhận một cách bền vững.

### INT-3. Đồng bộ Search

Products phải phát hành event về vòng đời product và variant. Search phải consume các event này theo cách idempotent và cập nhật read model. Thông tin khả dụng từ Inventory có thể được projection vào Search, nhưng Inventory vẫn là nguồn có thẩm quyền. Index phải hỗ trợ full rebuild mà không làm gián đoạn thao tác ghi catalog có thẩm quyền.

### INT-4. Quyền sở hữu Identity và Customer

Identity phải sở hữu credential, authentication, token issuance và trạng thái bảo mật tài khoản. CRM phải sở hữu hồ sơ khách hàng, địa chỉ, tùy chọn liên lạc và wishlist. Hai service phải chia sẻ customer ID ổn định, không nhạy cảm thông qua contract có version thay vì truy cập trực tiếp database của nhau.

### INT-5. Tính nhất quán của Promotion

Cart có thể hiển thị discount ước tính, nhưng Orders phải lấy quyết định promotion có thẩm quyền trong checkout. Việc đánh giá promotion phải nhận calculation timestamp đã xác định cùng các input liên quan về customer, product, quantity, currency và subtotal. Quyết định được áp dụng phải được lưu cùng đơn hàng.

### INT-6. Gửi Notification

Notifications phải consume business event có version thay vì được gọi từ domain entity. Các producer gồm Orders, Payments, Shipping, Inventory, Promotions, Identity và CRM. Quá trình xử lý notification phải tôn trọng tùy chọn khách hàng, sử dụng idempotency để ngăn gửi trùng, retry lỗi provider tạm thời và ghi nhận kết quả delivery mà không lưu nội dung nhạy cảm lâu hơn mức cần thiết.

## Yêu cầu phi chức năng

### NFR-1. Bảo mật và quyền riêng tư

- Mọi endpoint không công khai phải yêu cầu identity đã xác thực và authorization policy rõ ràng.
- Service phải sử dụng encrypted transport, secret được quản lý bên ngoài, credential theo least privilege, input validation, rate limiting và secure audit logging.
- Credential, token, payment data và personal data nhạy cảm không được xuất hiện trong log, error response, event hoặc analytics export.
- Identity phải dùng provider dựa trên tiêu chuẩn và cơ chế password hashing được hỗ trợ; endpoint kiểm tra credential đã scaffold không phải thiết kế authentication cho production.

### NFR-2. Độ bền dữ liệu và tính nhất quán

- Dữ liệu nghiệp vụ phải dùng durable storage do từng service sở hữu, kèm migration, backup, quy trình restore và retention policy.
- Optimistic concurrency hoặc cơ chế tương đương phải bảo vệ cart, inventory, promotion và workflow state khỏi lost update.
- Tính nhất quán liên service phải sử dụng reliable event, idempotency, reconciliation và Saga compensation rõ ràng thay vì distributed database transaction.

### NFR-3. Tính sẵn sàng và khả năng phục hồi

- Mỗi API có thể deploy phải cung cấp liveness và readiness check cho process cùng dependency bắt buộc.
- Lời gọi bên ngoài phải dùng timeout đã lập tài liệu, retry có giới hạn với backoff và circuit breaker khi phù hợp.
- Message lỗi phải được chuyển vào dead-letter path có thể quan sát và hỗ trợ replay có kiểm soát.
- Service-level objective và recovery target phải được thống nhất trước khi deploy production.

### NFR-4. Hiệu năng và khả năng mở rộng

- Phải xác định và load test mục tiêu hiệu năng cho catalog browsing, search, cart update, checkout acceptance và administrative report.
- API trả về collection phải dùng pagination có giới hạn và thực thi request-size limit.
- Search, reporting và các năng lực read-heavy khác phải có thể scale độc lập thông qua read model mà không lấy quyền sở hữu khỏi transactional service.

### NFR-5. Khả năng quan sát và kiểm toán

- Log, metric và distributed trace phải mang correlation ID xuyên suốt HTTP, message và các bước Saga.
- Operator phải có thể trace một đơn hàng từ checkout qua inventory, payment, shipping, compensation và notification delivery.
- Thay đổi authentication, promotion, refund, cancellation, return và administrative action phải tạo immutable audit record.

### NFR-6. Chất lượng và delivery

- Mỗi service phải có unit test cho domain rule, integration test cho infrastructure adapter và contract test cho API cùng event đã công bố.
- Workflow checkout và hậu mãi phải có end-to-end test cho các trường hợp thành công, từ chối, timeout, duplicate delivery, retry và compensation.
- Một clean checkout phải có thể restore, build, test và vượt qua dependency/security scan trong automated delivery pipeline.

## Khoảng trống cần hoàn thiện để sẵn sàng production tại thời điểm cập nhật

| Service hoặc khu vực | Nền tảng hiện tại | Yêu cầu trước production |
| --- | --- | --- |
| Cart | Cart aggregate, API operation, repository abstraction | Durable distributed storage, guest session, cart merge, concurrency, kiểm tra giá và inventory có thẩm quyền |
| Identity | Đăng ký, PBKDF2 hashing, kiểm tra credential | Identity provider đã chọn, phát hành và xác thực token, recovery, lockout/MFA policy, thực thi role/policy, durable storage |
| Promotions | Giảm giá phần trăm và số tiền cố định cơ bản | Eligibility, scope, usage limit, stacking, free shipping, atomic redemption, audit history, durable storage |
| Notifications | Channel model, status tracking, sender abstraction | Provider email/SMS/push thực tế, preference, template, event consumer, retry, deduplication, dead-letter handling, durable storage |
| Search | Product document, filter, sorting, index abstraction | Production search engine, pagination, relevance/popularity/newest behavior, event consumer, index rebuild và monitoring |
| Products | Template API | Catalog domain đầy đủ, persistence, administration, variant, image, quyền sở hữu giá, product lifecycle event |
| CRM | Nền tảng customer hiện có | Quản lý profile và address có authentication, communication preference, quyền sở hữu wishlist, privacy lifecycle |
| Orders và Saga | Submit order và demo Saga có compensation | Secure checkout, trusted calculation, durable repository, outbox/inbox, idempotency, history, cancellation, return, reconciliation |
| Platform | Các service tách biệt và solution có thể build | Quyết định gateway/routing, CORS, centralized error, health check, telemetry, test, deployment configuration, xử lý dependency vulnerability |

## Thứ tự triển khai

1. Hoàn thành các yêu cầu tiên quyết P1-P6 và productionize Identity, Products, Cart cùng shared money/pricing rule.
2. Triển khai secure checkout bằng cách tích hợp Cart, Promotions, Inventory, Payments, Shipping và Order Saga có durable state.
3. Productionize Search và Notifications thông qua product event và commerce event đáng tin cậy.
4. Cung cấp quản lý đơn hàng sau mua, sau đó là wishlist và verified review.
5. Xây dựng reporting và administration từ event-driven read model có audit.

Việc chuyển sang giai đoạn sau không miễn trừ các yêu cầu tiên quyết hoặc tiêu chí chấp nhận chưa hoàn thành ở giai đoạn trước.
