# Message failure and recovery runbook

## Failure policy

Inventory, Payments, Shipping và Orders dùng bounded retry cho lỗi transient: lần xử lý đầu cộng tối đa ba lần retry với khoảng chờ tăng dần 1, 3 và 5 giây. `ArgumentException`, `InvalidOperationException` và `KeyNotFoundException` được xem là lỗi business/validation nên không retry.

Sau khi consumer ném exception và hết retry, MassTransit chuyển message tới queue có hậu tố `_error`. Message gốc, exception metadata, `MessageId`, `CorrelationId` và headers được giữ để điều tra.

## Inspection

1. Xác định source queue và `_error` queue tương ứng trong RabbitMQ Management UI.
2. Tìm message bằng `MessageId`, `CorrelationId` hoặc order ID; không đưa payload chứa PII vào ticket hoặc log.
3. Xác định lỗi transient, lỗi dữ liệu hay poison message.
4. Sửa nguyên nhân và xác nhận consumer mới đã healthy trước khi replay.

## Controlled replay

- Không bật automatic infinite replay.
- Replay nguyên envelope để giữ transport `MessageId`; không tạo message nghiệp vụ mới.
- Replay từng batch nhỏ và theo dõi business record/outbox trước khi tiếp tục.
- Stable business `MessageId`, EF inbox và unique business key bảo vệ duplicate effects.
- Ghi lại operator, reason, source queue, message ID, correlation ID và thời điểm replay.

## Reconciliation

Saga ở trạng thái chờ lâu hơn deadline cấu hình phải được reconciliation job đánh dấu để điều tra. Job chỉ được phát lại command của bước còn thiếu với stable message identity; không được restart toàn workflow hoặc bỏ qua compensation.

## Deployment order

1. Bật RabbitMQ delayed-message exchange plugin trước khi deploy Orders; Orders dùng `UseDelayedMessageScheduler` cho saga deadline.
2. Backup Orders, Inventory, Payments và Shipping database.
3. Chạy migrations theo thứ tự:
   - Orders: `P4OrderSubmissionIdempotency`, `P4ReliableMessaging`, `P4SagaTimeoutRecovery`.
   - Inventory, Payments, Shipping: `P4ReliableMessaging`.
4. Deploy Inventory, Payments và Shipping consumer trước Orders producer.
5. Xác nhận outbox delivery service, RabbitMQ endpoints và `_error` queues.
6. Deploy Orders. Redis saga keys cũ không còn authoritative; chỉ xóa sau khi xác nhận không còn workflow đang chạy hoặc đã migrate/reconcile.
7. Thực hiện một smoke order với `Idempotency-Key`, kiểm tra `OrderWorkflows`, outbox delivery và scheduled timeout.

## Timeout and reconciliation configuration

Orders đọc các cấu hình sau từ `OrderWorkflow`:

- `InventoryTimeout`: mặc định 2 phút.
- `PaymentTimeout`: mặc định 3 phút.
- `ShippingTimeout`: mặc định 10 phút.
- `ReconciliationInterval`: mặc định 1 phút, runtime không cho vòng lặp nhỏ hơn 10 giây.
- `MaximumRecoveryAttempts`: mặc định 3.

Scheduled timeout và reconciliation có thể cùng phát một timeout event nhưng sử dụng cùng stable business `MessageId`. Late timeout được saga discard/ignore theo state và compensation command vẫn idempotent.

Operator recovery endpoint:

```http
POST /api/v1/order-workflows/{orderId}/reconcile
Authorization: Bearer <token with orders.manage.fulfillment>
Content-Type: application/json

{
  "reason": "Payment provider timeout confirmed by operator."
}
```

Endpoint chỉ hỗ trợ workflow đang chờ Inventory, Payment hoặc Shipping. Mọi lần gọi được ghi vào `OrderWorkflowRecovery` với actor, reason, action, message ID và timestamp. Khi đạt `MaximumRecoveryAttempts`, API trả conflict và yêu cầu điều tra thủ công.
