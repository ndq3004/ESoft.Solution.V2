# Reusable Feature Discovery and Planning Prompt

Use this prompt to analyze and plan one feature from `Requirements.md`.

Replace these inputs before use:

- `{FEATURE_NUMBER}`: the feature number in `Requirements.md`, for example `2`.
- `{ISSUE_NUMBER}`: the corresponding GitHub issue number, for example `3`. Leave it empty if no issue exists yet.

## Prompt

```text
Hãy thực hiện discovery và planning cho Feature {FEATURE_NUMBER} trong `Requirements.md` của project hiện tại.

Mục tiêu của phiên làm việc này là tạo ra hai tài liệu để tôi review:

1. Business/domain design specification.
2. Codex implementation plan chi tiết.

Không bắt đầu implement code. Không commit, push, tạo pull request hoặc cập nhật GitHub issue nếu tôi chưa yêu cầu riêng.

### Giai đoạn 1 — Khảo sát ngữ cảnh

1. Đọc toàn bộ `Requirements.md`, không chỉ riêng phần Feature {FEATURE_NUMBER}.
2. Xác định và đọc các phần liên quan trực tiếp:
   - Purpose.
   - Document status and terminology.
   - Prerequisite features.
   - Service ownership and current implementation.
   - Feature {FEATURE_NUMBER}.
   - Integration requirements liên quan.
   - Non-functional requirements liên quan.
   - Production-readiness gaps và delivery priority liên quan.
3. Khảo sát cấu trúc solution, service owner, supporting services, domain model, API, persistence, message contracts, tests và các implementation hiện có liên quan đến feature.
4. Đọc các file hướng dẫn của repository như `AGENTS.md`, nếu có.
5. Tóm tắt ngắn gọn hiện trạng, khoảng trống và các ràng buộc đã phát hiện trước khi thiết kế.

### Giai đoạn 2 — Brainstorm business domain

Sử dụng skill `superpowers:brainstorming` để làm rõ business domain trước khi viết plan.

Quy tắc brainstorming:

1. Tập trung trước hết vào business behavior, terminology, ownership, invariants, lifecycle, actors và các service boundary; chưa đi sâu vào task triển khai.
2. Mỗi lượt chỉ xử lý một quyết định business để tránh trộn nhiều vấn đề.
3. Với mỗi quyết định:
   - Đưa ra 2–3 lựa chọn thực tế.
   - Nêu ngắn gọn trade-off của từng lựa chọn.
   - Đặt lựa chọn khuyến nghị lên đầu.
   - Tự chọn lựa chọn khuyến nghị và tiếp tục, trừ khi quyết định đó có thể làm thay đổi đáng kể phạm vi, ownership hoặc kết quả kinh doanh; trong trường hợp đó hãy dừng và hỏi tôi.
   - Ghi lại quyết định đã chọn để đưa vào design spec.
4. Không hỏi lại những điều có thể xác định đáng tin cậy từ requirements hoặc codebase.
5. Áp dụng YAGNI: ghi rõ nội dung thuộc scope hiện tại, nội dung deferred và nội dung thuộc feature/service khác.
6. Nếu feature quá lớn cho một design và một implementation plan, đề xuất cách chia nhỏ và dừng để tôi duyệt phạm vi.

Ít nhất phải làm rõ các nhóm quyết định phù hợp với feature:

- Business glossary và aggregate/entity/value object chính.
- Actor, permission và use case.
- Lifecycle hoặc state transition.
- Business invariants và validation rules.
- Authoritative owner cho từng loại dữ liệu và quyết định.
- Đồng bộ giữa service bằng versioned API hoặc event.
- Idempotency, concurrency và consistency expectation.
- Public/admin behavior và error semantics.
- Audit, security, privacy và observability.
- Migration, compatibility và nội dung deferred.

Sau khi đủ thông tin, đề xuất 2–3 hướng thiết kế tổng thể, nêu trade-off và chọn hướng khuyến nghị.

### Giai đoạn 3 — Viết design specification

Trình bày thiết kế theo từng phần hợp lý và bảo đảm các quyết định business nhất quán. Sau đó tạo file:

`docs/superpowers/specs/{CURRENT_DATE}-{FEATURE_SLUG}-design.md`

Trong đó:

- `{CURRENT_DATE}` dùng định dạng `YYYY-MM-DD` theo ngày hiện tại.
- `{FEATURE_SLUG}` là tên feature dạng lowercase kebab-case.

Design spec nên bao gồm những phần áp dụng được:

- Purpose.
- Confirmed business decisions.
- Approaches considered và lựa chọn cuối cùng.
- Scope và out of scope.
- Business glossary.
- Domain/aggregate boundaries.
- Lifecycle và business invariants.
- Application commands and queries.
- API hoặc event contract design.
- Persistence/read-model design.
- Service ownership và integration flow.
- Authorization, audit và observability.
- Error, concurrency và failure behavior.
- Testing strategy.
- Migration và compatibility.
- Acceptance-criteria mapping.
- Open questions chỉ khi thực sự không thể quyết định an toàn.

Tự review design spec trước khi bàn giao:

1. Không còn `TBD`, `TODO`, placeholder chưa thay thế hoặc section dở dang.
2. Không có mâu thuẫn giữa requirements, business decisions, ownership và thiết kế.
3. Mỗi requirement quan trọng được ánh xạ tới thiết kế hoặc được ghi rõ là out of scope/deferred.
4. Thuật ngữ được dùng nhất quán.
5. Mọi cross-service write đều tuân thủ authoritative ownership; supporting service không ghi trực tiếp vào data store của service khác.
6. Phạm vi đủ nhỏ để chuyển thành một implementation plan khả thi.

Sau khi tạo và self-review design spec, dừng lại để tôi review. Không tạo implementation plan cho đến khi tôi trả lời rằng design đã được duyệt.

### Giai đoạn 4 — Viết implementation plan sau khi design được duyệt

Chỉ sau khi tôi duyệt design, sử dụng skill `superpowers:writing-plans` để tạo implementation plan cho Codex thực thi.

Tạo file:

`docs/superpowers/plans/{CURRENT_DATE}-{FEATURE_SLUG}.md`

Plan phải:

1. Dựa trên design spec đã duyệt và kiểm tra lại codebase hiện tại.
2. Chia thành các task nhỏ, theo thứ tự dependency và có checkpoint hợp lý.
3. Với mỗi task, chỉ rõ:
   - Mục tiêu và business/design decision được đáp ứng.
   - File cần tạo hoặc sửa bằng đường dẫn chính xác.
   - Test cần viết trước theo TDD.
   - Bước xác nhận test thất bại vì đúng lý do.
   - Thay đổi implementation tối thiểu để test qua.
   - Lệnh test/verification cụ thể và kết quả mong đợi.
4. Bao gồm domain, application, persistence, API/contracts, events/integration, authorization, migration, compatibility, observability và documentation khi phù hợp.
5. Không dùng mô tả mơ hồ như “implement service” hoặc “add tests”; mỗi bước phải đủ rõ để một Codex session khác thực thi.
6. Không giả định file hoặc abstraction chưa kiểm tra tồn tại.
7. Giữ nguyên authoritative service ownership và tránh direct cross-service database access.
8. Kết thúc bằng full verification phù hợp với repository.

Tự review implementation plan:

- Đối chiếu từng phần với design spec và acceptance criteria.
- Kiểm tra path, project name, dependency order và command.
- Loại bỏ placeholder, bước trùng lặp và scope không cần thiết.
- Bảo đảm test-first và verification evidence xuất hiện trong từng task quan trọng.
- Bảo đảm plan không âm thầm thay đổi business decision đã duyệt.

Sau khi tạo và self-review implementation plan, dừng lại để tôi review. Không implement code.

### Giai đoạn 5 — GitHub issue khi được yêu cầu riêng

Issue đích: #{ISSUE_NUMBER}.

Chỉ khi tôi yêu cầu cập nhật issue, hãy đính kèm đúng hai file design và plan vào issue tương ứng, trong cùng một comment nếu có thể. Xác nhận cả hai tên file và attachment link đã xuất hiện trên issue. Không thay thế nội dung file, không đổi định dạng và không tạo commit chỉ để upload file.

Trong mọi báo cáo, nêu rõ:

- File nào đã tạo hoặc sửa.
- Quyết định business quan trọng đã chọn.
- Nội dung nào còn chờ tôi review.
- Không tuyên bố hoàn thành nếu chưa có verification evidence mới.
```

## Example for Feature 2

Before using the prompt for Feature 2, replace:

```text
{FEATURE_NUMBER} = 2
{ISSUE_NUMBER} = <the GitHub issue that represents Feature 2>
```

The feature slug should be derived from the title in `Requirements.md`, for example:

```text
product-search-filtering-and-sorting
```

## Apply Prompt After Design and Plan Approval

Use the following prompt only after both the design specification and implementation plan have been reviewed and approved.

Replace:

- `{FEATURE_NUMBER}` with the approved feature number.
- `{DESIGN_FILE}` with the design-spec path.
- `{PLAN_FILE}` with the implementation-plan path.

```text
Design spec và implementation plan của Feature {FEATURE_NUMBER} đã được duyệt.

Design spec:

`{DESIGN_FILE}`

Implementation plan:

`{PLAN_FILE}`

Hãy triển khai feature theo implementation plan đã duyệt.

### Skills và execution strategy

1. Đọc lại design spec, implementation plan, repository instructions và codebase hiện tại.
2. Sử dụng skill `superpowers:using-git-worktrees` để tạo hoặc xác nhận workspace cô lập. Không triển khai trực tiếp trên `main` hoặc `master` nếu chưa có sự đồng ý rõ ràng của tôi.
3. Nếu môi trường hỗ trợ subagents, sử dụng `superpowers:subagent-driven-development`. Nếu không, sử dụng `superpowers:executing-plans`.
4. Sử dụng `superpowers:test-driven-development` cho từng thay đổi implementation.
5. Sử dụng `superpowers:verification-before-completion` trước mọi tuyên bố hoàn thành.
6. Khi toàn bộ plan hoàn tất và đã được xác minh, sử dụng `superpowers:finishing-a-development-branch` để trình bày các lựa chọn bàn giao.

### Review trước khi triển khai

Trước khi sửa code:

1. Review nghiêm túc toàn bộ design spec và implementation plan.
2. Đối chiếu mọi file path, project, abstraction, dependency và verification command với codebase hiện tại.
3. Xác nhận plan vẫn tuân thủ các business decision, authoritative service ownership, acceptance criteria và scope đã duyệt.
4. Tạo checklist tương ứng với các task trong plan và thực hiện theo dependency order.
5. Nếu phát hiện mâu thuẫn, thiếu dependency, bước không khả thi hoặc plan không còn phù hợp với codebase, hãy dừng và báo rõ vấn đề cho tôi trước khi sửa code. Không tự thay đổi business decision hoặc mở rộng scope.

### Quy tắc triển khai

Với từng task trong plan:

1. Đánh dấu task đang thực hiện.
2. Viết test trước theo plan.
3. Chạy test và xác nhận test thất bại vì đúng behavior còn thiếu, không phải do lỗi setup.
4. Viết lượng implementation tối thiểu để test qua.
5. Chạy verification cụ thể của task và đọc đầy đủ kết quả.
6. Chỉ đánh dấu task hoàn thành khi có verification evidence mới.
7. Giữ thay đổi trong đúng phạm vi task; không thực hiện unrelated refactoring.

Trong suốt quá trình:

- Thực hiện task theo đúng thứ tự dependency.
- Không bỏ qua test, migration, contract, authorization, observability hoặc compatibility step đã có trong plan.
- Không ghi trực tiếp vào data store của service khác.
- Không âm thầm thay đổi business decision đã duyệt.
- Bảo toàn các thay đổi không liên quan đang có trong worktree.
- Khi gặp blocker, test thất bại lặp lại hoặc instruction không rõ, hãy dừng và hỏi; không phỏng đoán.
- Không commit, push, tạo pull request, merge hoặc cập nhật GitHub issue nếu tôi chưa yêu cầu riêng.

### Verification và bàn giao

Sau khi hoàn thành mọi task:

1. Chạy toàn bộ verification phù hợp với repository và được yêu cầu trong plan.
2. Xác nhận kết quả thực tế, bao gồm số test thành công/thất bại và exit status khi có.
3. Đối chiếu implementation với design spec và acceptance criteria lần cuối.
4. Báo cáo:
   - Task đã hoàn thành.
   - File đã tạo hoặc sửa.
   - Migration hoặc contract đã thêm/thay đổi.
   - Verification command đã chạy và kết quả.
   - Nội dung deferred, blocker hoặc rủi ro còn lại.
5. Không tuyên bố feature hoàn thành nếu verification chưa thành công đầy đủ.
6. Dừng để tôi chọn cách bàn giao branch; không tự commit, push, tạo PR hoặc merge.
```

### Apply example for Feature 2

```text
{FEATURE_NUMBER} = 2
{DESIGN_FILE} = docs/superpowers/specs/<feature-2-design-file>.md
{PLAN_FILE} = docs/superpowers/plans/<feature-2-plan-file>.md
```
