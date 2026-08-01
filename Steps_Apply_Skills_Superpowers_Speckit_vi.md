# Quy trình áp dụng Superpowers và Spec Kit vào project

> English version: [Steps_Apply_Skills_Superpowers_Speckit.md](Steps_Apply_Skills_Superpowers_Speckit.md)

## 1. Mục đích

Tài liệu này mô tả quy trình áp dụng Superpowers và Spec Kit vào một project đã tồn tại, đặc biệt là `ESoft.Solution.V2`.

Mục tiêu của quy trình:

- giúp coding agent hiểu đúng knowledge hiện tại của project;
- tái sử dụng các tài liệu Markdown đã có;
- tránh tạo nhiều bản specification hoặc implementation plan cạnh tranh;
- phân định rõ trách nhiệm giữa project, Spec Kit và Superpowers;
- áp dụng TDD, systematic debugging, code review và verification có kỷ luật;
- thử nghiệm trên phạm vi nhỏ trước khi mở rộng ra toàn project.

Đây có thể được xem là một **Project Skill Onboarding Process** hoặc **AI Development Workflow Integration Process**:

```text
Discover
→ Audit knowledge
→ Route context
→ Install skills
→ Assign ownership
→ Pilot
→ Validate
→ Standardize
→ Scale
```

## 2. Mô hình tổng thể

Việc áp dụng skills gồm ba lớp:

```text
Project knowledge
→ Workflow framework
→ Individual skills
```

### 2.1. Project knowledge

Knowledge là những thông tin mô tả project:

- requirements;
- kiến trúc;
- service và bounded-context boundaries;
- business rules;
- API và message contracts;
- architecture decisions;
- testing strategy;
- security và operations;
- build, test và deployment instructions.

Knowledge thuộc về project, không thuộc riêng Superpowers hoặc Spec Kit.

### 2.2. Workflow framework

- Spec Kit quản lý quá trình specification-driven development.
- Superpowers quản lý kỷ luật thiết kế, triển khai, kiểm thử, debug, review và hoàn thành.

### 2.3. Individual skills

Ví dụ:

- brainstorming;
- writing plans;
- test-driven development;
- systematic debugging;
- code review;
- verification before completion;
- worktree isolation;
- subagent-driven development.

## 3. Nguyên tắc kết hợp

Không chạy toàn bộ workflow của Spec Kit và toàn bộ workflow của Superpowers cho cùng một feature.

Cả hai đều có khả năng:

- làm rõ yêu cầu;
- tạo specification;
- thiết kế giải pháp;
- tạo implementation plan;
- chia nhỏ task;
- thực hiện task.

Nếu không phân định trách nhiệm, project có thể xuất hiện:

- hai specification;
- hai implementation plan;
- hai task list;
- tài liệu nằm đồng thời trong `.specify/` và `docs/superpowers/`;
- các artifact mâu thuẫn nhau;
- agent lặp lại quá trình hỏi, thiết kế và lập kế hoạch;
- chi phí và thời gian xử lý tăng không cần thiết.

Quy tắc cốt lõi:

> Spec Kit là nguồn sự thật cho feature specification, plan và tasks. Superpowers là cơ chế thực thi, TDD, debugging, review và verification.

## 4. Phân chia trách nhiệm

| Trách nhiệm | Chủ sở hữu |
|---|---|
| Shared project knowledge | Project |
| Quy tắc điều phối agent | `AGENTS.md` |
| Project constitution | Spec Kit |
| Feature requirements | Spec Kit |
| Requirements clarification | Spec Kit |
| Feature technical plan | Spec Kit |
| Feature task breakdown | Spec Kit |
| Cross-artifact consistency analysis | Spec Kit |
| Worktree/branch isolation | Superpowers |
| Test-driven implementation | Superpowers |
| Systematic debugging | Superpowers |
| Task execution discipline | Superpowers |
| Code review | Superpowers |
| Verification before completion | Superpowers |
| Finishing development branch | Superpowers |
| Architecture decisions | Project ADRs |
| Implementation hiện tại | Source code, tests, migrations và configuration |

Khi một feature đã có artifact của Spec Kit, không sử dụng Superpowers để tạo specification hoặc plan cạnh tranh.

## 5. Knowledge hiện có của ESoft.Solution.V2

Project hiện đã có nhiều tài liệu có giá trị:

```text
README.md
Requirements.md
Requirements_vi.md
TestStrategy.md
docs/architecture/
docs/contracts/
docs/development/
docs/implementations/
docs/operations/
docs/security/
ServiceManagerment/docs/
ServiceManagerment/STEPS-TO-BUILD/
tests/ESoft.Web.Playwright/
```

Các tài liệu này có thể giúp Superpowers và Spec Kit hiểu project. Tuy nhiên, agent không “học” chúng theo nghĩa huấn luyện model. Agent đọc chúng làm context tại thời điểm thực hiện task.

Không mặc định mọi file Markdown đều đúng. Tài liệu có thể:

- đúng với implementation hiện tại;
- mô tả intent chưa được triển khai;
- chỉ là kế hoạch lịch sử;
- đã hoàn thành một phần;
- lỗi thời;
- mâu thuẫn với code hoặc tài liệu khác.

Source code, tests, migrations và runtime configuration cung cấp bằng chứng về implementation hiện tại. Requirements và architecture documents mô tả intent và constraints. Khi hai nguồn mâu thuẫn, agent phải báo cáo thay vì âm thầm chọn một nguồn.

## 6. Cấu trúc knowledge đề xuất

Không cần di chuyển toàn bộ tài liệu hiện tại ngay lập tức. Trước tiên có thể dùng `AGENTS.md` để trỏ tới các vị trí hiện hữu.

Về dài hạn có thể chuẩn hóa theo cấu trúc:

```text
/
├─ AGENTS.md
├─ README.md
├─ docs/
│  ├─ knowledge/
│  │  ├─ project-overview.md
│  │  ├─ architecture.md
│  │  ├─ domain-glossary.md
│  │  ├─ business-rules.md
│  │  ├─ integration-contracts.md
│  │  ├─ testing-strategy.md
│  │  └─ operations.md
│  ├─ decisions/
│  │  └─ ADR-0001-example.md
│  └─ superpowers/
│     ├─ specs/
│     └─ plans/
├─ .specify/
│  └─ memory/
│     └─ constitution.md
└─ specs/
   └─ <feature>/
      ├─ spec.md
      ├─ plan.md
      └─ tasks.md
```

Quy tắc lưu trữ:

- kiến thức dài hạn dùng chung nằm trong `docs/`;
- quyết định kiến trúc nằm trong ADR;
- nguyên tắc phát triển ổn định nằm trong constitution;
- requirement, plan và tasks của một feature nằm trong artifact Spec Kit;
- không copy cùng một nội dung vào nhiều nơi;
- artifact feature nên liên kết tới tài liệu canonical.

## 7. Quy trình áp dụng từng bước

### Bước 1 — Cài và xác nhận Superpowers

Trong Codex App:

1. Mở **Plugins**.
2. Vào nhóm **Coding**.
3. Tìm **Superpowers**.
4. Nhấn `+` để cài đặt.
5. Đóng và mở lại task của project.

Prompt kiểm tra:

```text
Hãy liệt kê các skill Superpowers hiện có. Chưa sửa bất kỳ file nào.
```

Kết quả mong đợi có các skill tương tự:

- `brainstorming`;
- `writing-plans`;
- `test-driven-development`;
- `systematic-debugging`;
- `verification-before-completion`;
- `requesting-code-review`.

Không tiếp tục nếu Codex chưa nhận diện được Superpowers.

### Bước 2 — Tạo nhánh tích hợp riêng

Không thiết lập trực tiếp trên nhánh chính:

```powershell
git switch -c codex/integrate-speckit-superpowers
git status
```

Điều kiện hoàn thành:

- đang ở nhánh tích hợp;
- working tree sạch;
- thay đổi có thể review và hoàn tác độc lập.

### Bước 3 — Audit knowledge hiện tại

Chưa di chuyển, đổi tên hoặc xóa tài liệu.

Prompt audit:

```text
Hãy audit knowledge hiện tại của repository này.

Trước tiên đọc toàn bộ file Markdown có liên quan, sau đó đối chiếu với
source code, tests, migrations và configuration hiện tại.

Chưa sửa production code và chưa di chuyển hoặc xóa tài liệu.

Hãy tạo báo cáo phân loại tài liệu thành:

1. requirement hiện hành;
2. kiến trúc và service boundary;
3. integration/API contract;
4. business rule;
5. testing strategy;
6. operations và security;
7. architecture decision;
8. implementation plan lịch sử;
9. tài liệu lỗi thời, chưa được kiểm chứng hoặc mâu thuẫn với code.

Với mỗi tài liệu, cho biết:

- phạm vi áp dụng;
- trạng thái đề xuất: Current, Draft, Historical, Superseded hoặc
  Needs Verification;
- tài liệu có thể làm nguồn sự thật hay không;
- tài liệu/code nào đang mâu thuẫn;
- vị trí canonical được đề xuất.

Code, tests, migrations và runtime configuration là bằng chứng về
implementation hiện tại. Không tự động kết luận rằng code đúng còn tài liệu
sai; hãy báo mâu thuẫn để người dùng quyết định.
```

Lưu báo cáo đề xuất tại:

```text
docs/knowledge-audit.md
```

Người dùng phải duyệt báo cáo trước khi tổ chức lại tài liệu.

### Bước 4 — Tạo `AGENTS.md`

Tạo `AGENTS.md` ở thư mục gốc:

```md
# ESoft Solution Agent Instructions

## Required context

Before designing or implementing a change, read:

1. `README.md`
2. `Requirements.md` or `Requirements_vi.md`
3. Relevant documents under `docs/architecture/`
4. Relevant documents under `docs/contracts/`
5. Relevant operational, security, and testing documents
6. The active Spec Kit feature artifacts, when present

For ServiceManagerment changes, also read the relevant documents under
`ServiceManagerment/docs/`.

## Sources of truth

Source code, tests, migrations, and runtime configuration describe the current
implementation.

Requirements and architecture documents describe intended behavior and
constraints.

When documentation and implementation conflict:

- report the conflict;
- do not silently choose one;
- determine which artifact must be updated;
- include the approved documentation update in the task.

## Workflow ownership

Spec Kit owns:

- constitution;
- feature requirements;
- requirements clarification;
- feature plan;
- feature tasks;
- consistency analysis.

Superpowers owns:

- worktree isolation;
- test-driven implementation;
- systematic debugging;
- implementation discipline;
- code review;
- verification before completion;
- finishing the development branch.

When an active Spec Kit feature exists:

- its `spec.md`, `plan.md`, and `tasks.md` are authoritative;
- do not create competing Superpowers specs or plans;
- do not use Superpowers brainstorming or writing-plans unless explicitly asked;
- use Superpowers to implement, test, review, and verify its tasks.

## Architecture constraints

Preserve service ownership and bounded-context boundaries.

Changes to integration contracts, saga transitions, persistence, authentication,
authorization, or multiple services require an approved specification and plan.

Business-logic changes require regression tests.

## Completion

Before reporting completion:

1. verify behavior against the active specification;
2. run relevant tests and builds;
3. verify integration and migration impacts;
4. update affected documentation;
5. report commands executed and actual results.
```

Kiểm tra thay đổi:

```powershell
git diff -- AGENTS.md
```

Sau khi duyệt:

```powershell
git add AGENTS.md docs/knowledge-audit.md
git commit -m "docs: define shared agent knowledge workflow"
```

### Bước 5 — Cài Spec Kit

Spec Kit sử dụng `uv` và `specify`.

Cài `uv` trên Windows:

```powershell
winget install --id astral-sh.uv -e
```

Đóng và mở lại terminal:

```powershell
uv --version
```

Cài một phiên bản Spec Kit được pin:

```powershell
uv tool install specify-cli --from git+https://github.com/github/spec-kit.git@vX.Y.Z
```

Thay `vX.Y.Z` bằng release đã chọn.

Kiểm tra:

```powershell
specify --version
```

Nên dùng version cố định thay vì lấy trực tiếp từ nhánh `main`.

### Bước 6 — Khởi tạo Spec Kit

Thực hiện trong nhánh tích hợp:

```powershell
specify init --here --force --integration codex --integration-options="--skills"
```

`--force` cần thiết vì project đã có file. Sau khi chạy phải kiểm tra:

```powershell
git status --short
git diff
```

Kiểm tra đặc biệt:

- `.specify/`;
- skills hoặc prompts được tạo cho Codex;
- file hiện hữu có bị ghi đè không;
- thay đổi có nằm đúng phạm vi hay không.

Chỉ stage các file đã kiểm tra:

```powershell
git add .specify
git add <cac-file-tich-hop-khac-da-duoc-kiem-tra>
git commit -m "chore: initialize Spec Kit for Codex"
```

Không dùng `git add .` nếu chưa kiểm tra tất cả thay đổi.

### Bước 7 — Tạo project constitution

Prompt:

```text
Create the project constitution for this existing .NET 8 solution.

Before writing it, read:

- `AGENTS.md`
- `README.md`
- `Requirements.md`
- `TestStrategy.md`
- `docs/architecture/`
- `docs/contracts/`
- `docs/security/`
- `docs/operations/`

The constitution must establish these principles:

1. Respect bounded-context and service ownership boundaries.
2. Domain and Application layers must not depend on Infrastructure.
3. Integration-contract changes require compatibility and rollout analysis.
4. Saga changes require transition, retry, idempotency, failure and
   compensation analysis.
5. Business behavior must be developed or changed with regression tests.
6. Database migrations are service-owned and must include deployment and
   rollback considerations.
7. Existing shared documentation must be referenced rather than duplicated.
8. Spec Kit owns feature spec, plan and task artifacts.
9. Superpowers owns TDD, systematic debugging, review and verification during
   implementation.
10. No completion claim is allowed without relevant build and test evidence.

If existing documents conflict, report the conflict before finalizing the
constitution.
```

Kiểm tra:

```text
.specify/memory/constitution.md
```

Constitution chỉ chứa nguyên tắc ổn định. Không đưa requirement hoặc chi tiết triển khai của một feature cụ thể vào constitution.

### Bước 8 — Kết nối Spec Kit với shared knowledge

Trong constitution, thêm nguyên tắc tương đương:

```md
## Shared project knowledge

All specifications and implementation plans must be consistent with:

- `README.md`
- `Requirements.md`
- `TestStrategy.md`
- relevant documents under `docs/architecture/`
- relevant documents under `docs/contracts/`
- relevant documents under `docs/security/`
- relevant documents under `docs/operations/`
- applicable architecture decision records

Feature specifications must reference these documents rather than duplicate
their content.

If a feature changes shared architecture, business rules, or integration
contracts, updating the corresponding shared document is part of the feature's
definition of done.
```

Prompt khi tạo feature:

```text
Trước khi tạo hoặc cập nhật feature spec, hãy đọc `AGENTS.md`,
`.specify/memory/constitution.md` và các tài liệu project liên quan.

Hãy tham chiếu tới tài liệu dùng chung thay vì sao chép nội dung.

Nếu requirement mâu thuẫn với knowledge hiện tại, hãy báo mâu thuẫn trong
bước clarify.
```

### Bước 9 — Chọn feature thí điểm

Không bắt đầu bằng:

- thay đổi Saga lớn;
- authentication hoặc authorization;
- integration contract nhiều service;
- database migration nhiều service;
- refactor toàn solution.

Feature pilot nên:

- nằm trong một bounded context;
- có phạm vi nhỏ;
- có thể kiểm thử;
- không yêu cầu rollout phức tạp;
- có kết quả dễ quan sát.

Ví dụ:

- thêm một validation rule;
- bổ sung một endpoint nhỏ;
- thêm một business rule trong Promotions;
- sửa một bug có thể tạo regression test.

### Bước 10 — Tạo artifact bằng Spec Kit

Thực hiện theo thứ tự:

```text
speckit-constitution
→ speckit-specify
→ speckit-clarify
→ speckit-plan
→ speckit-tasks
→ speckit-analyze
```

Tùy integration, các thao tác có thể xuất hiện dưới dạng command hoặc Codex skill.

Trong toàn bộ quá trình, yêu cầu agent đọc:

- `AGENTS.md`;
- `.specify/memory/constitution.md`;
- shared project documents liên quan;
- source code hiện tại;
- tests;
- migrations và configuration nếu có liên quan.

Chỉ tiếp tục triển khai khi:

- requirement đã đủ rõ;
- plan phù hợp kiến trúc;
- tasks có file path và verification rõ ràng;
- bước analysis không còn mâu thuẫn quan trọng.

### Bước 11 — Triển khai bằng Superpowers

Sau khi Spec Kit artifacts được duyệt:

```text
Hãy triển khai feature Spec Kit hiện tại bằng các skill Superpowers phù hợp.

Trước khi sửa code, đọc đầy đủ:

- `AGENTS.md`;
- `.specify/memory/constitution.md`;
- các tài liệu shared knowledge liên quan;
- `spec.md`;
- `plan.md`;
- `tasks.md`.

Quy tắc:

- Spec Kit artifacts là nguồn sự thật cho requirement, plan và tasks.
- Không tạo thêm Superpowers spec hoặc implementation plan.
- Dùng test-driven-development cho thay đổi hành vi.
- Dùng systematic-debugging nếu test, build hoặc runtime thất bại.
- Thực hiện code review theo spec sau khi triển khai.
- Dùng verification-before-completion trước khi kết luận.
- Nếu phát hiện spec hoặc plan sai, dừng và đề xuất sửa artifact nguồn; không
  tự ý đi lệch plan.
- Báo chính xác test/build nào đã chạy và kết quả thực tế.
```

Workflow thực thi:

```text
Spec Kit artifacts
→ Superpowers worktree/isolation
→ test-driven-development
→ systematic-debugging khi cần
→ requesting-code-review
→ verification-before-completion
→ finishing-development-branch
```

Không sử dụng Superpowers `brainstorming` hoặc `writing-plans` khi Spec Kit đã sở hữu spec và plan, trừ khi người dùng chủ động yêu cầu thay thế artifact.

### Bước 12 — Đánh giá pilot

Kiểm tra:

- có tạo hai specification không;
- có tạo hai implementation plan không;
- agent có đọc `AGENTS.md` và constitution không;
- implementation có bám `tasks.md` không;
- code có giữ đúng service boundaries không;
- tests có được viết và thực sự chạy không;
- verification có bằng chứng không;
- tài liệu dùng chung có được cập nhật khi behavior dài hạn thay đổi không;
- workflow có tạo quá nhiều overhead cho phạm vi feature không.

Pilot thành công khi:

- chỉ có một nguồn requirement/plan/tasks;
- thay đổi được kiểm thử;
- kết quả build/test được báo chính xác;
- không có mâu thuẫn knowledge bị bỏ qua;
- chi phí workflow tương xứng với độ rủi ro.

### Bước 13 — Chuẩn hóa

Sau pilot:

- điều chỉnh `AGENTS.md`;
- điều chỉnh constitution;
- chuẩn hóa prompt;
- ghi lại build/test commands;
- bổ sung missing knowledge;
- đánh dấu tài liệu lịch sử hoặc lỗi thời;
- quy định loại task nào cần Spec Kit;
- quy định loại task nào chỉ cần một số Superpowers skills.

Metadata khuyến nghị cho tài liệu canonical:

```md
---
status: current
owner: architecture
last-verified: YYYY-MM-DD
source-of-truth: true
---
```

Các trạng thái có thể sử dụng:

- `Current`;
- `Draft`;
- `Implemented`;
- `Partially Implemented`;
- `Historical`;
- `Superseded`;
- `Needs Verification`.

### Bước 14 — Mở rộng dần

Chỉ áp dụng workflow đầy đủ cho feature lớn sau khi pilot ổn định:

- thay đổi message contract;
- thay đổi Saga transition hoặc compensation;
- database migration;
- authentication và authorization;
- feature nhiều service;
- thay đổi kiến trúc.

Với feature lớn, nên chia thành các slice độc lập. Mỗi slice có spec, plan, tasks và verification riêng.

## 8. Workflow theo kích thước task

### 8.1. Task nhỏ

Ví dụ:

- typo;
- cấu hình nhỏ;
- rename cục bộ;
- validation đơn giản;
- bug nhỏ đã biết phạm vi.

Workflow:

```text
Superpowers systematic-debugging khi là bug
→ regression test nếu behavior thay đổi
→ minimal fix
→ verification-before-completion
```

Không cần Spec Kit, brainstorming hoặc plan dài.

Prompt:

```text
Đây là thay đổi nhỏ. Bỏ qua brainstorming, worktree và planning.
Dùng systematic-debugging nếu cần tìm root cause, thêm regression test,
sửa tối thiểu và chạy verification-before-completion.
```

### 8.2. Task trung bình

Ví dụ:

- endpoint mới;
- business rule trong một service;
- MediatR use case;
- repository implementation.

Có thể dùng:

```text
Spec Kit specify/clarify/plan/tasks
→ Superpowers TDD
→ review
→ verification
```

Nếu requirement đã rất rõ và phạm vi hẹp, có thể chỉ dùng Superpowers.

### 8.3. Task lớn hoặc rủi ro cao

Ví dụ:

- integration contract;
- Saga;
- persistence;
- security;
- nhiều bounded context.

Workflow đầy đủ:

```text
Spec Kit constitution
→ specify
→ clarify
→ plan
→ tasks
→ analyze
→ Superpowers isolation
→ TDD
→ debugging
→ review
→ verification
→ finish branch
```

## 9. Quy tắc riêng cho ESoft.Solution.V2

### 9.1. Integration contract

Specification và plan phải đánh giá:

- compatibility với message/API cũ;
- versioning;
- queue đang tồn tại;
- consumer rollout order;
- unfinished Saga state;
- Redis keys;
- migration hoặc drain/purge requirements;
- backward/forward compatibility.

### 9.2. Saga

Phải mô tả:

- happy path;
- transition table;
- lỗi ở từng bước;
- retry và redelivery;
- duplicate message;
- idempotency;
- compensation;
- out-of-order events;
- persisted Saga state;
- integration tests.

### 9.3. Persistence

Phải mô tả:

- service ownership của database;
- EF Core migration;
- rollout order;
- backward compatibility;
- data migration;
- rollback;
- backup/restore considerations;
- validation sau deployment.

### 9.4. Layer boundaries

Giữ nguyên hướng phụ thuộc:

```text
API → Application → Domain
Infrastructure → Application/Domain ports
```

Domain và Application không phụ thuộc trực tiếp vào Infrastructure.

### 9.5. Verification

Tùy phạm vi thay đổi, verification có thể bao gồm:

- targeted unit tests;
- service-level tests;
- solution build;
- integration tests;
- Playwright tests;
- API health checks;
- Swagger/OpenAPI verification;
- migration validation;
- RabbitMQ/Redis/Saga flow validation.

Agent không được tuyên bố hoàn thành chỉ vì code trông hợp lý.

## 10. Cách dùng tài liệu Markdown cũ

Tài liệu cũ vẫn hữu ích nếu còn chính xác.

Không nên:

- xóa toàn bộ plan cũ;
- copy tài liệu vào `.specify/`;
- để agent tự coi mọi plan cũ là đã hoàn thành;
- dùng tên file mà không ghi trạng thái.

Nên:

- audit trước;
- đánh dấu trạng thái;
- xác định canonical document;
- chuyển tài liệu đã thay thế sang trạng thái Historical/Superseded;
- dùng liên kết thay vì copy;
- ghi ngày kiểm chứng gần nhất;
- cập nhật knowledge trong definition of done khi feature thay đổi behavior dài hạn.

## 11. Anti-patterns cần tránh

### 11.1. Kích hoạt mọi skill cho mọi task

Không dùng:

```text
Hãy dùng tất cả Superpowers và làm thay đổi này.
```

Điều này có thể tạo workflow quá nặng.

### 11.2. Hai nguồn specification

Không để cả hai cùng tạo:

```text
specs/<feature>/spec.md
docs/superpowers/specs/<feature>-design.md
```

cho cùng một feature.

### 11.3. Hai nguồn plan

Không để Spec Kit `plan.md` và Superpowers plan cùng điều khiển implementation.

### 11.4. Copy knowledge

Không copy toàn bộ architecture hoặc business rules vào mỗi feature spec. Feature spec chỉ tham chiếu và ghi phần thay đổi.

### 11.5. Coi tài liệu là đúng tuyệt đối

Luôn đối chiếu với code, tests, migrations và configuration.

### 11.6. Khởi tạo trên nhánh chính

Không chạy `specify init --force` trên nhánh chính khi chưa kiểm tra file được tạo hoặc ghi đè.

### 11.7. Hoàn thành không có bằng chứng

Không chấp nhận:

```text
The code should work.
```

Yêu cầu:

- lệnh đã chạy;
- kết quả thực tế;
- test nào pass/fail;
- phần nào chưa kiểm chứng;
- giới hạn môi trường nếu có.

## 12. Checklist áp dụng

### Trước khi cài đặt

- [ ] Git working tree sạch.
- [ ] Đã tạo nhánh tích hợp.
- [ ] Đã xác định tài liệu hiện có.
- [ ] Đã xác định build/test commands.
- [ ] Đã xác định phạm vi pilot.

### Knowledge

- [ ] Đã audit Markdown.
- [ ] Đã xác định canonical documents.
- [ ] Đã ghi nhận tài liệu lỗi thời/mâu thuẫn.
- [ ] Đã tạo `AGENTS.md`.
- [ ] Đã xác định quy tắc xử lý conflict.

### Superpowers

- [ ] Plugin đã cài.
- [ ] Codex nhận diện các skill.
- [ ] Đã quy định skill nào dùng theo loại task.
- [ ] Đã quy định verification trước completion.

### Spec Kit

- [ ] `uv` đã cài.
- [ ] `specify` đã cài và pin version.
- [ ] Spec Kit được init trên nhánh riêng.
- [ ] Đã review toàn bộ file được tạo.
- [ ] Constitution đã liên kết shared knowledge.

### Pilot

- [ ] Feature pilot có phạm vi nhỏ.
- [ ] Spec đã được clarify.
- [ ] Plan và tasks đã được analyze.
- [ ] Superpowers không tạo artifact cạnh tranh.
- [ ] TDD/debug/review/verification đã được sử dụng phù hợp.
- [ ] Build và tests có bằng chứng.

### Sau pilot

- [ ] Đã đánh giá overhead.
- [ ] Đã cập nhật `AGENTS.md`.
- [ ] Đã cập nhật constitution.
- [ ] Đã chuẩn hóa prompts.
- [ ] Đã quyết định phạm vi mở rộng.

## 13. Quy trình vận hành lâu dài

### Feature thông thường

```text
Đọc AGENTS.md và shared knowledge
→ Spec Kit specify/clarify/plan/tasks/analyze
→ Superpowers TDD/debug/review/verification
→ cập nhật code và knowledge
→ hoàn tất branch/PR
```

### Bug nhỏ

```text
Đọc context liên quan
→ Superpowers systematic-debugging
→ regression test
→ minimal fix
→ verification
```

### Thay đổi kiến trúc

```text
Audit current state
→ Spec Kit specification và plan
→ tạo/cập nhật ADR
→ analyze consistency
→ Superpowers implementation và review
→ verification
→ cập nhật shared knowledge
```

## 14. Cách sử dụng End to End

Phần này mô tả quy trình vận hành bình thường sau khi Superpowers, Spec Kit, `AGENTS.md`, constitution và shared project knowledge đã được thiết lập.

### 14.1. Điều kiện trước khi sử dụng

Trước khi bắt đầu một ticket, cần kiểm tra:

- agent có thể đọc ticket;
- `AGENTS.md` đã định nghĩa knowledge routing và workflow ownership;
- `.specify/memory/constitution.md` tồn tại và còn hiệu lực;
- canonical project documents đã được xác định;
- trạng thái Git sạch hoặc đã được hiểu rõ;
- ticket có đủ business context hoặc có thể được clarify;
- các Spec Kit và Superpowers skills cần thiết đã khả dụng.

Prompt không cần lặp lại các quy tắc ổn định nếu chúng đã nằm trong `AGENTS.md`, constitution và canonical documentation.

### 14.2. Definition of Ready cho ticket

Một feature ticket nên chứa hoặc liên kết tới:

- business objective;
- scope;
- out-of-scope khi cần;
- acceptance criteria;
- dependencies và prerequisites;
- bounded context hoặc service bị ảnh hưởng;
- requirement và architecture documents liên quan;
- các quyết định đã được duyệt;
- những câu hỏi chưa được giải quyết.

Ticket là điểm vào project knowledge, không phải nguồn sự thật duy nhất.

Nếu ticket chưa đầy đủ, `speckit-clarify` phải xử lý các điểm mơ hồ quan trọng trước khi lập plan. Agent không được tự tạo ra quyết định về ownership, security, money, contract, persistence hoặc rollout.

### 14.3. Chọn workflow

Dùng workflow nhỏ nhất tương xứng với task:

| Loại ticket | Workflow khuyến nghị |
|---|---|
| Chỉ sửa tài liệu | Đọc context → sửa → kiểm tra liên kết và consistency |
| Bug nhỏ, phạm vi rõ | Superpowers systematic debugging → regression test → minimal fix → verification |
| Implementation nhỏ, requirement rõ | Đọc context → Superpowers TDD → review → verification |
| Feature mới hoặc thay đổi behavior đáng kể | Spec Kit specification workflow → phê duyệt → Superpowers implementation workflow |
| Public contract, Saga, persistence, security hoặc nhiều service | Full Spec Kit workflow → approval gates → full Superpowers implementation và verification |

Không bắt buộc Spec Kit cho mọi typo hoặc bug cục bộ. Không được bỏ qua specification và planning cho feature liên service có rủi ro cao.

### 14.4. Feature workflow End to End

Vòng đời feature thông thường:

```text
Ticket
  ↓
Đọc AGENTS.md + constitution + linked knowledge
  ↓
speckit-specify
  ↓
speckit-clarify
  ↓
Duyệt specification
  ↓
speckit-plan
  ↓
Duyệt plan
  ↓
speckit-tasks
  ↓
speckit-analyze
  ↓
Duyệt artifacts
  ↓
Superpowers implementation + TDD
  ↓
Systematic debugging khi cần
  ↓
Code review
  ↓
Verification before completion
  ↓
Cập nhật tài liệu + hoàn tất branch/PR
```

Mỗi approval gate có một mục đích:

1. **Duyệt specification** xác nhận xây dựng cái gì và vì sao.
2. **Duyệt plan** xác nhận kiến trúc và hướng triển khai.
3. **Duyệt tasks** xác nhận decomposition, dependencies và verification.
4. **Duyệt hoàn thành** xác nhận bằng chứng implementation thỏa specification.

### 14.5. Giai đoạn 1 — Tạo specification

Với GitHub:

```text
Use the Spec Kit `speckit-specify` skill to create the feature specification
for GitHub issue #123.

Read the complete issue, comments, linked artifacts, `AGENTS.md`, the project
constitution, relevant canonical documentation, and the current implementation.

Treat the issue as feature input, not as the sole source of project truth.
Verify prerequisites and consistency with the current implementation. Record
material gaps, conflicts, assumptions, and unresolved decisions. Ask for
clarification when a decision cannot safely be inferred.

Create the specification only. Do not modify production code, create an
implementation plan, or invoke a competing Superpowers planning workflow.
```

Với Azure DevOps:

```text
Use the Spec Kit `speckit-specify` skill to create the feature specification
for Azure DevOps work item AB#123.

Read the complete work item, discussion, parent and dependency links,
attachments, linked artifacts, `AGENTS.md`, the project constitution, relevant
canonical documentation, and the current implementation.

Verify prerequisites and consistency. Record missing requirements, conflicts,
assumptions, and unresolved decisions instead of inventing them.

Create the specification only. Do not modify production code or create an
implementation plan in this phase.
```

Khi ticket ánh xạ đến requirement có sẵn:

```text
Use the Spec Kit `speckit-specify` skill for GitHub issue #123.

The issue maps to Feature 1 in `Requirements.md`. Read the issue, that feature,
its applicable prerequisites, `AGENTS.md`, the constitution, relevant canonical
documentation, and the current implementation.

Create the specification only. Report prerequisite gaps and unresolved
decisions; do not modify production code.
```

Sau `speckit-specify`, chạy clarification:

```text
Use the Spec Kit `speckit-clarify` skill on the active specification.

Read existing project knowledge and code before asking questions. Resolve only
material ambiguity. Do not ask questions already answered by an authoritative
artifact. Present user decisions one at a time, record approved answers in the
specification, and do not modify production code.
```

Checklist duyệt specification:

- business objective rõ ràng;
- scope và out-of-scope rõ ràng;
- prerequisites đã thỏa hoặc đã được ghi nhận;
- acceptance scenarios đo lường được;
- ownership boundaries không mơ hồ;
- assumptions quan trọng được hiển thị;
- non-functional requirements đã được thêm khi áp dụng;
- chưa thêm implementation plan quá sớm.

### 14.6. Giai đoạn 2 — Tạo và kiểm tra plan

Sau khi duyệt specification:

```text
Use the Spec Kit `speckit-plan` skill for the approved specification associated
with GitHub issue #123.

Read `AGENTS.md`, the constitution, the complete approved specification,
referenced canonical documentation, and the current implementation.

Create one authoritative technical plan that preserves service ownership,
architecture boundaries, compatibility, security, persistence, observability,
testing, migration, rollout, rollback, and documentation requirements as
applicable.

Identify exact existing or proposed repository paths. Report blockers when an
approved requirement depends on a missing prerequisite. Do not create a
Superpowers plan and do not modify production code.
```

Checklist duyệt plan:

- design thỏa mọi acceptance criterion;
- service và data ownership rõ ràng;
- dependencies đúng hướng;
- public contracts và compatibility được xử lý;
- persistence và concurrency được xử lý;
- security và authorization được xử lý;
- tests và verification đã được lập kế hoạch;
- rollout, rollback và documentation impacts đã được bao gồm;
- kiến trúc không cần thiết hoặc mang tính suy đoán đã bị loại bỏ.

### 14.7. Giai đoạn 3 — Tạo tasks và phân tích artifacts

Tạo tasks:

```text
Use the Spec Kit `speckit-tasks` skill for GitHub issue #123.

Generate tasks only from the approved specification and plan. Each task must
include an exact file path, the requirement it satisfies, dependencies, the
test or verification to perform, and a parallel marker only when the work is
truly independent.

Order behavioral work as RED → GREEN → REFACTOR. Include required contract,
migration, authorization, integration, documentation, and final verification
tasks. Do not implement yet.
```

Phân tích consistency:

```text
Use the Spec Kit `speckit-analyze` skill for GitHub issue #123.

Check the specification, plan, and tasks for requirement coverage,
contradictions, missing prerequisites, duplicated ownership, architecture
violations, missing tests, missing operational work, and over-engineering.

Correct problems in the artifact that owns them, then rerun analysis until no
material issue remains. Do not modify production code.
```

Checklist duyệt artifacts:

- mọi acceptance criterion ánh xạ tới một hoặc nhiều task;
- mọi task ánh xạ tới requirement hoặc enabling prerequisite đã duyệt;
- dependencies được sắp xếp đúng;
- test tasks đứng trước behavioral implementation;
- verification commands cụ thể;
- không có specification hoặc plan thứ hai;
- analysis không còn finding quan trọng chưa giải quyết.

### 14.8. Giai đoạn 4 — Triển khai bằng Superpowers

Sau khi tất cả Spec Kit artifacts được duyệt:

```text
Implement the approved Spec Kit artifacts for GitHub issue #123 using the
applicable Superpowers execution, test-driven-development,
systematic-debugging, code-review, and verification-before-completion skills.

Before modifying code, read `AGENTS.md`, the constitution, the complete
`spec.md`, `plan.md`, `tasks.md`, and all referenced canonical documents.

Artifact ownership:

- Spec Kit `spec.md` is the authoritative requirement.
- Spec Kit `plan.md` is the authoritative technical plan.
- Spec Kit `tasks.md` is the authoritative task breakdown.
- Do not invoke Superpowers brainstorming or writing-plans.
- Do not create competing specification or plan documents.

Execute tasks in dependency order. For behavioral changes, follow
RED → GREEN → REFACTOR and record actual test results. Use
systematic-debugging to establish root cause before changing production code
for unexpected failures.

Stop and report a blocker if the implementation contradicts an approved
artifact. Propose a change to the artifact that owns the decision instead of
silently deviating from it.

Before claiming completion, review the implementation against every acceptance
criterion and use verification-before-completion.

The final report must include completed task identifiers, acceptance criteria
satisfied, files changed, migrations or contract changes, exact verification
commands and results, unverified runtime dependencies, known limitations, and
follow-up work.
```

Trong quá trình triển khai:

- dùng branch hoặc worktree sạch;
- bảo toàn các thay đổi không liên quan của người dùng;
- cập nhật tiến độ theo `tasks.md`;
- viết failing test trước behavioral production code;
- thực hiện thay đổi nhỏ nhất thỏa artifact đã duyệt;
- review specification compliance trước code quality;
- cập nhật canonical documentation khi behavior dài hạn thay đổi;
- không đánh dấu acceptance criterion hoàn thành nếu chưa có bằng chứng.

### 14.9. Giai đoạn 5 — Review và verification

Prompt review:

```text
Use the appropriate Superpowers code-review skill to review the implementation
for GitHub issue #123 against the approved `spec.md`, `plan.md`, and `tasks.md`.

First review specification compliance, then code quality. Report findings by
severity with exact file and line references. Treat missing acceptance
criteria, security defects, data corruption risks, contract breaks, and
unverified migrations as blocking issues.
```

Prompt verification:

```text
Use the Superpowers `verification-before-completion` skill for GitHub issue
#123.

Map every acceptance criterion to current evidence. Run the relevant targeted
tests, builds, contract checks, migration checks, integration tests, and
runtime smoke tests required by the approved plan.

Report exact commands and actual results. Clearly identify anything that could
not be verified. Do not claim completion while a required acceptance criterion
or blocking review finding remains unresolved.
```

Điều kiện hoàn thành:

- mọi acceptance criterion đã duyệt có bằng chứng;
- tests và builds bắt buộc đều pass;
- blocking review findings đã được giải quyết;
- migrations và contracts được kiểm tra khi áp dụng;
- canonical documentation được cập nhật;
- limitations còn lại được ghi rõ;
- branch hoặc PR mô tả đúng phạm vi đã delivery.

### 14.10. Workflow cho bug nhỏ

Với bug nhỏ và phạm vi rõ:

```text
Use the appropriate Superpowers systematic-debugging,
test-driven-development, and verification-before-completion skills for GitHub
issue #456.

Read the issue, `AGENTS.md`, relevant canonical documentation, current code,
and tests. Establish the root cause before modifying production code. Add a
failing regression test, implement the smallest valid fix, run relevant
verification, and report exact results.

Do not create Spec Kit artifacts unless the fix changes an approved
requirement, public contract, architecture decision, or has broader scope than
the ticket indicates.
```

Chuyển bug sang full Spec Kit workflow khi điều tra phát hiện:

- intended behavior chưa rõ;
- thay đổi public contract;
- cần data migration;
- thay đổi thiết kế security hoặc authorization;
- behavior liên service;
- có nhiều product decision hợp lý;
- phạm vi lớn hơn đáng kể so với ticket.

### 14.11. Prompt tối giản dùng hằng ngày

Khi project routing đã đáng tin cậy, prompt hằng ngày có thể ngắn.

Bắt đầu specification:

```text
Use `speckit-specify` for GitHub issue #123.
```

Clarify:

```text
Use `speckit-clarify` for the active specification associated with GitHub
issue #123. Do not implement.
```

Plan:

```text
Use `speckit-plan` for the approved specification associated with GitHub
issue #123. Do not implement.
```

Tasks và analysis:

```text
Use `speckit-tasks`, then `speckit-analyze`, for GitHub issue #123.
Do not implement yet.
```

Implement:

```text
Implement the approved Spec Kit artifacts for GitHub issue #123 using the
applicable Superpowers implementation, TDD, debugging, review, and verification
skills. Do not create a competing specification or plan.
```

Prompt ngắn chỉ an toàn khi:

- ticket access hoạt động;
- `AGENTS.md` route agent đúng;
- constitution còn hiệu lực;
- canonical documents dễ tìm;
- ticket đạt Definition of Ready;
- approval gates vẫn được tuân thủ.

### 14.12. Quy tắc ticket khuyến nghị cho `AGENTS.md`

Thêm policy sau vào `AGENTS.md`:

```md
## Ticket-driven workflow

When a task references a GitHub issue or Azure DevOps work item:

1. Read the complete ticket, comments, parent item, dependencies, attachments,
   and linked artifacts available to the agent.
2. Map the ticket to the relevant requirement or feature document.
3. Read the constitution and canonical documents relevant to the affected
   bounded context.
4. Inspect the current implementation and tests before producing artifacts.
5. Treat the ticket as feature input, not as the sole source of project truth.
6. Report conflicts between the ticket, canonical documentation, and code.
7. Do not invent material business or ownership decisions.
8. Use clarification when a decision cannot safely be inferred.
9. Keep feature-specific requirements in the Spec Kit artifacts.
10. Do not duplicate shared project knowledge in the feature specification.

## Workflow selection

For a new feature ticket:

1. `speckit-specify`
2. `speckit-clarify`
3. user approval
4. `speckit-plan`
5. user approval
6. `speckit-tasks`
7. `speckit-analyze`
8. artifact approval
9. Superpowers implementation, TDD, review, and verification

For a small bug ticket:

1. Superpowers systematic debugging
2. regression test
3. minimal fix
4. verification before completion

Do not require Spec Kit for a small, well-scoped bug unless it changes an
approved requirement or public contract.
```

## 15. Kết luận

Superpowers và Spec Kit có thể dùng chung hiệu quả khi tất cả agent và skills:

- đọc cùng một project knowledge;
- tuân theo cùng `AGENTS.md`;
- sử dụng constitution chung;
- chỉ có một nguồn specification, plan và tasks;
- có ranh giới trách nhiệm rõ ràng;
- được kiểm chứng bằng pilot nhỏ;
- báo hoàn thành dựa trên bằng chứng.

Mô hình cuối cùng:

```text
Shared project knowledge + ADRs
                ↓
             AGENTS.md
                ↓
      Spec Kit constitution
                ↓
    Spec → Clarify → Plan → Tasks → Analyze
                ↓
   Superpowers TDD → Debug → Review → Verify
                ↓
 Code + Tests + Updated Knowledge + Delivery
```
