# KẾ HOẠCH TRIỂN KHAI FULLSTACK ỨNG DỤNG HRM TOÀN DIỆN CHO CODEX (`FE_Hrm` & MODULE `Hrm` TRONG `OnePortal`)

> **Mục tiêu**: Xây dựng ứng dụng **Quản trị Nhân sự, Chấm công Đa phương thức, Tính lương & Bảo hiểm theo Luật Việt Nam (`appKey = "hrm"`, `FE_Hrm` chạy ở dev port `5181`, schema DB `hrm`)**, tích hợp trọn vẹn vào nền tảng đa công ty **OnePortal** (`.NET 10` Modular Monolith + `YARP Gateway :54612` + `FE_Portal :5176` + `FE_Tenant :5175`), với giao diện **Pagedone Evolved** — kế thừa bố cục sáng rõ từ bản mẫu `https://pagedone.io/templates/preview/hr-managment-dashboard` và nâng cấp thành sản phẩm SaaS hiện đại, mượt mà, sắc nét, không lỗi tĩnh và không chi tiết thừa.
>
> **Bản mẫu UI tương tác đã dựng sẵn cho Codex tham chiếu**: [pagedone-evolved.html](file:///c:/Source/TemplateLandingPage/PromtAI/.gemini/results/ui-previews/hrm/pagedone-evolved.html) (mở trên trình duyệt để xem bố cục Pagedone Evolved, Light/Dark mode, 4 góc nhìn Timeline Ngày/Tuần/Tháng/Năm, Trạm chấm công GPS/Wi-Fi/Khuôn mặt và Bộ tính thử Lương/BHXH 2026).
>
> **Quy tắc bàn giao**: Tài liệu này nằm tại `PromtAI/.gemini/results/plan-codex-hrm-platform.md`. Khi triển khai, Codex đọc plan này và code trực tiếp vào `BE/`, `FE_Hrm/`, `FE_Portal/`, `FE_Tenant/`, `scripts/`. Không đọc hoặc sửa thư mục `PromtAI/.gemini/` ngoài việc tham chiếu kế hoạch này.

---

## 0. ĐỐI CHIẾU UI THAM CHIẾU (`Pagedone HR Management Dashboard`) & NÂNG CẤP GIAO DIỆN

### 0.1. Kết quả khảo sát trực quan mẫu Pagedone (`hr-managment-dashboard`)
Qua kiểm tra giao diện thực tế của `https://pagedone.io/templates/preview/hr-managment-dashboard`:
- **Điểm mạnh cần kế thừa**:
  1. Bố cục Dashboard **2 cột bất đối xứng (~2/3 trái + ~1/3 phải)** rất thoáng và dễ quét mắt:
     - Cột trái trên: **Thẻ kép** gồm **lưới KPI 2×2** có đường kẻ hairline phân ô + **Biểu đồ cột xếp chồng bo tròn 7 ngày (`Employee Tracker`)** hiển thị xu hướng theo ngày (`Mon`–`Sun` / `T2`–`CN`) với tooltip tương tác.
     - Cột trái dưới: **Bảng trạng thái nhân sự (`Employees Status`)** có avatar, họ tên + email 2 dòng, phòng ban, ngày gia nhập, pill trạng thái (`Active`, `Inactive`, `Onboarding`) và menu hành động `⋮`.
     - Cột phải trên: **Danh sách lịch trình/cảnh báo (`Upcoming Schedule`)** với thẻ nhấn vạch dọc trái (`border-l-2`) theo 3 mức độ màu (`Critical` đỏ, `Urgent` hổ phách, `Routine` ngọc lục bảo), người phụ trách và khung giờ.
     - Cột phải dưới: **Bảng tin nội bộ (`Announcement`)** hiển thị avatar + chấm trạng thái màu + tiêu đề + mốc thời gian.
  2. Sidebar trái gọn gàng có khả năng thu gọn thành **icon rail**, phân tách nhóm `MENU` (nghiệp vụ chính) và `USER` (tích hợp & cấu hình), cùng cụm avatar tài khoản ở chân thanh điều hướng.
  3. Header thoáng: trái là tiêu đề ngữ cảnh, phải là cụm tìm kiếm, thông báo, nút phụ viền mảnh (`Chấm công`) và 1 nút CTA chính màu Indigo (`+ Thêm nhân sự`).

- **Các khiếm khuyết của bản mẫu tĩnh cần sửa triệt để để UI "lung linh, hiện đại và chuyên nghiệp hơn"**:
  1. Bản gốc Pagedone bị lỗi CSS/JS tĩnh (`currentModal is not defined`, nút thu gọn sidebar `>`, ô tìm kiếm, filter `Today`, nút `+ Add Employee` đều chết; sai chính tả `"Annoucement"`, `"5Discuss"`, `"departement"`). Toàn bộ các nút/modal/filter/dropdown ở `FE_Hrm` phải **hoạt động thật 100%** nối API thật.
  2. Thay lời chào sáo `"Welcome back, Ronald!"` và chuỗi giả `"PRODUCT A"` bằng **ngữ cảnh vận hành thực tế**: `"Tổng quan Nhân sự · Tháng 11/2026"` kèm badge trạng thái **Kỳ công** & **Kỳ lương**, chuỗi biểu đồ thật (*Đúng giờ / Đi muộn · Về sớm / Nghỉ phép · Công tác*).
  3. Mở rộng **một hệ ngôn ngữ thị giác đồng nhất** ("Pagedone Evolved — Tactile Luminous Executive Workspace") cho toàn bộ các màn hình chuyên sâu không có trong bản mẫu (Timeline ca làm việc Ngày/Tháng/Năm, Chấm công GPS/Wi-Fi/Khuôn mặt, Phép/OT/Công tác/Điều xe, Bảng lương & Phiếu lương, Hiếu hỉ, Bảo hiểm VN).

### 0.2. Hệ thống Design Tokens & Nguyên tắc Thẩm mỹ (`FE_Hrm/src/styles/tokens.css`)
- **Chế độ sáng mặc định (Light-first High-Legibility SaaS) + Dark Mode tùy chọn**:
  - `--bg-canvas`: `#F6F7FB` (nền xám ngọc lạnh dịu mắt khi làm việc dài giờ)
  - `--bg-surface`: `#FFFFFF` (thẻ/panel chính)
  - `--bg-subtle`: `#F1F3F9` (ô hover, header bảng, segmented control track)
  - `--bg-glass`: `rgba(255, 255, 255, 0.82)` kết hợp `backdrop-filter: blur(16px) saturate(1.25)` (**chỉ dùng** cho Header sticky, thanh Command Bar `⌘K`, Popover và Quick Check-in Dock — giữ cho bảng công/lương phẳng và sắc nét tuyệt đối)
  - `--border-hairline`: `rgba(15, 23, 42, 0.08)` (`--border-strong`: `rgba(15, 23, 42, 0.14)`)
  - `--text-primary`: `#0F172A`, `--text-secondary`: `#475569`, `--text-muted`: `#64748B`
  - **Accent & Semantic Tokens** (đảm bảo tương phản WCAG >= 4.5:1):
    - `--accent`: `#4F46E5` (Indigo 600), `--accent-hover`: `#4338CA`, `--accent-soft`: `#EEF2FF`, `--accent-ink`: `#3730A3`
    - `--good`: `#059669` / `--good-soft`: `#ECFDF5` (Đúng giờ, Đang làm, Đã duyệt, Đã chi)
    - `--warn`: `#D97706` / `--warn-soft`: `#FFFBEB` (Thử việc, Đi muộn, Chờ duyệt, Sắp hết hạn HĐ)
    - `--info`: `#0284C7` / `--info-soft`: `#F0F9FF` (Nghỉ phép, Công tác, BHYT/BHXH)
    - `--danger`: `#E11D48` / `--danger-soft`: `#FFF1F2` (Vắng KP, Trễ nhiều, Báo giảm, Hết hạn)
    - `--violet`: `#7C3AED` / `--violet-soft`: `#F5F3FF` (OT, Ca đêm, Hiếu hỉ/Phúc lợi)
  - **Dark Mode (`:root[data-theme="dark"]`)**: `--bg-canvas: #0B0E17`, `--bg-surface: #121726`, `--bg-subtle: #1A2136`, `--border-hairline: rgba(255, 255, 255, 0.09)`, `--text-primary: #F8FAFC`, `--text-secondary: #CBD5E1`, `--accent: #6366F1`.
- **Typography**:
  - Tiêu đề & Heading: `'Be Vietnam Pro'` / `'Plus Jakarta Sans'` (weight `600`–`700`, hỗ trợ đầy đủ dấu tiếng Việt, **không** dùng `700–900` tràn lan hoặc chữ nghiêng trong heading).
  - Nội dung & Bảng biểu: `'Inter Variable'`, `'Inter'`, `system-ui, sans-serif` (cỡ `13px–14px` cho bảng dày dữ liệu, sentence case toàn bộ nhãn).
  - Số liệu & Mã định danh: `'JetBrains Mono Variable'`, `ui-monospace, monospace` với **`font-variant-numeric: tabular-nums`** cho mọi con số: giờ vào/ra `08:02`, số công `22.5`, lương `24.850.000 đ`, mã NV `NV-0014`, mã BHXH.
- **Iconography & Micro-motion**:
  - Chỉ dùng một bộ icon **`lucide-react`** (`16px`/`18px`, `strokeWidth={1.75}`), không dùng emoji làm icon UI.
  - Transition mượt có chọn lọc (`transition-[background-color,border-color,color,transform,opacity] duration-150 ease-out`), hỗ trợ đầy đủ `@media (prefers-reduced-motion: reduce)`, không `animate-pulse` vô nghĩa trên dữ liệu tĩnh, không glow màu lòe loẹt hay gradient text.

---

## 1. TÍCH HỢP HỆ SINH THÁI ONEPORTAL (`appKey = "hrm"`)

Codex cập nhật đầy đủ các điểm đăng ký chuẩn của OnePortal để `hrm` hoạt động như ứng dụng độc lập và nhúng mượt trong Portal:

| Thành phần | File cần sửa | Thay đổi cụ thể |
|---|---|---|
| **Domain Constants** | `BE/src/Domain/Entities/Tenancy/TenantDefaults.cs` | Thêm `public static readonly Guid HrmId = Guid.Parse("6ba7809b-1af1-42ad-80e7-a2da9d58c006");` và thêm `"hrm"` vào `ApplicationKeys = ["landing", "quoting", "photoprint", "travel", "virtualfit", "restaurant", "hrm"];`. |
| **DbContext Scoping** | `BE/src/Persistence/ApplicationDbContext.cs` | Trong `ApplicationFor(Type type)`: thêm nhánh `: type.Namespace?.Contains(".Hrm", StringComparison.Ordinal) == true ? "hrm"`; khai báo toàn bộ `DbSet<Hrm...>` của module mới. |
| **Seed & Provisioning** | `BE/src/Persistence/Initialization/DatabaseInitializer.cs` | Đăng ký `new HrmFoundationSeed()` vào `Steps`; thêm nhánh `"hrm" => "HRM & Payroll"` trong `SeedAsync`; kiểm tra `to_regclass('hrm."Employees"')` trước khi tạo `PlatformApplication`. |
| **Tenant Removal & Purge** | `BE/src/Persistence/Repositories/Tenancy/TenantStore.Removal.cs` | Trong `DeleteAsync`: bổ sung kiểm tra dữ liệu phát sinh HRM (nhân viên/bảng công/bảng lương không phải demo); trong `PurgeApplicationRowsAsync`: thêm `case "hrm":` xóa sạch dữ liệu bảng `hrm.*` đúng thứ tự FK theo `TenantId`. |
| **Tenant Routing** | `BE/src/API/Middlewares/TenantRoutingMiddleware.cs` | Thêm `remainder.StartsWith("/hrm", StringComparison.OrdinalIgnoreCase)` vào danh sách chặn đường dẫn lồng sai; thêm nhánh `else if (path.Equals("/api/v1/hrm", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/v1/hrm/", StringComparison.OrdinalIgnoreCase)) context.Items[SelectionKey] = ("hrm-default", "hrm");` (hoặc bảo toàn chuẩn `/t/{tenantKey}/api/v1/hrm/...`). |
| **API Rate Limit & CORS** | `BE/src/API/Program.cs` & `appsettings.json` | Thêm rate limiter policy `"hrm-careers"` (chống spam nộp CV public: 20 req/phút/IP+tenant) và `"hrm-punch"` (60 req/phút/user); thêm `"http://localhost:5181"` vào `Cors:AllowedOrigins` cả ở `API` (`appsettings.json` + fallback trong `Program.cs`) và `Gateway` (lưu ý `FE_Restaurant` đang dùng `5180`, nên `FE_Hrm` dùng `5181`). |
| **YARP Gateway** | `BE/src/Gateway/appsettings.json` & `Program.cs` | Thêm route `"hrm-careers"` (`/t/{tenantKey}/api/v1/hrm/careers/apply`, `POST`, policy `"hrm-careers"`) và `"hrm"` (`/t/{tenantKey}/api/v1/hrm/{**remainder}`) trỏ cluster `"hrm"` (hoặc `"platform"` tới `http://127.0.0.1:54611/`); bổ sung `"http://localhost:5181"` vào fallback origins ở `Gateway/Program.cs`. |
| **Architecture Test** | `BE/test/Architecture.Tests/TenantArchitectureTests.cs` | Thêm `[Fact] public void HrmModule_DoesNotCallOtherApplicationUseCases()` và cập nhật các rule isolation module khác nếu cần để bảo đảm `Hrm` độc lập tuyệt đối. |
| **Portal Shell** | `FE_Portal/src/applications.js` & `FE_Portal/.env.example` | Thêm `VITE_HRM_ORIGIN` (`localPort = '5181'`), đưa `{ key: 'hrm', name: 'HRM & Payroll', description: 'Nhân sự, chấm công đa phương thức, bảng lương & bảo hiểm VN', origin: uniqueOrigin(hrmOrigin) }` vào `Applications`. |
| **Tenant Admin Store** | `FE_Tenant/src/applications.js` | Thêm `{ key: 'hrm', name: 'HRM & Payroll', icon: UsersRound, description: 'Quản lý nhân sự, ca làm việc, chấm công GPS/Face, lương & BHXH.' }` vào `applications`. |
| **Arch Verification** | `scripts/verify-frontend-architecture.mjs` | Thêm `'FE_Hrm'` vào mảng `apps` và vào danh sách app kiểm tra bắt buộc `scopeRequest`, `assertCurrentScope`, `test`, `build`. |

---

## 2. KIẾN TRÚC BACKEND MODULE `Hrm` (`BE/`) — SCHEMA `"hrm"`

> **Ràng buộc bắt buộc để pass 100% `BE/test/Architecture.Tests/`**:
> 1. `BE/src/Contract/Services/V1/Hrm/<SubModule>/`: CHỈ dùng đúng 3 tên file `Command.cs`, `Query.cs`, `Response.cs` (`SolutionStructureTests.cs`).
> 2. `BE/src/Application/UseCases/V1/Commands/Hrm/<SubModule>/` và `.../Queries/Hrm/<SubModule>/`: Handler kết thúc bằng `*Handler.cs` (độ sâu 4 từ `V1`); Validator nằm trong subfolder `Validators/` kết thúc bằng `*Validator.cs` (độ sâu 5 từ `V1`).
> 3. `BE/src/Domain/Entities/Hrm/`: Mọi entity kế thừa `AggregateRoot<Guid>` hoặc `TenantEntity<Guid>` (`ITenantEntity`), không đặt file `.cs` trực tiếp ở root `Domain/Entities/`.
> 4. Mọi bảng đặt trong schema `"hrm"` (`builder.ToTable("...", "hrm")`); mọi unique index phải có `TenantId` (EF `ApplicationDbContext` tự chuyển hoặc cấu hình tường minh `(TenantId, ...)`).
> 5. Các trường ngày không gắn múi giờ (ngày sinh, ngày lễ, ngày ký/hết hạn HĐ, ngày làm việc, kỳ công) dùng **`DateOnly`**, giờ ca làm việc dùng **`TimeOnly`**, chỉ dùng **`DateTime` (UTC)** cho thời điểm thực tế (`PunchTimeUtc`, `CreatedAtUtc`, `ApprovedAtUtc`) để tránh lệch 1 ngày khi đổi múi giờ.

### 2.1. Thiết kế Entities theo 9 Phân hệ (`BE/src/Domain/Entities/Hrm/`)

#### Nhóm 1: Tổ chức & Hồ sơ Nhân sự (Core HR)
1. **`HrmBranch`**: `Id`, `Code` (unique/tenant), `Name`, `Address`, `InsuranceRegion` (`1` | `2` | `3` | `4` — xác định lương tối thiểu vùng VN), `Latitude (double?)`, `Longitude (double?)`, `GeofenceRadiusMeters (int)`, `TimezoneId` (`"Asia/Ho_Chi_Minh"`), `IsHeadquarters (bool)`, `IsActive (bool)`.
2. **`HrmDepartment`**: `Id`, `BranchId (Guid?)`, `ParentDepartmentId (Guid?)`, `Code` (unique/tenant), `Name`, `ManagerEmployeeId (Guid?)`, `CostCenterCode`, `DefaultRegimeId (Guid?)`, `SortOrder`, `IsActive`.
3. **`HrmPosition`**: `Id`, `Code` (unique/tenant), `Name`, `JobLevel` (Intern/Junior/Middle/Senior/Lead/Manager/Director), `DepartmentId (Guid?)`, `MinSalary (decimal?)`, `MaxSalary (decimal?)`, `IsActive`.
4. **`HrmEmployee`**:
   - Định danh & liên kết tài khoản: `Id`, `UserId (Guid?)` (liên kết mềm tới `platform."Users"` — kiểm tra membership trước khi gắn!), `EmployeeCode` (`NV-0001`, unique/tenant), `BadgeCode` (`CARD-0001`, unique/tenant khi không null — dùng cho quẹt thẻ từ!), `FullName`, `AvatarUrl`, `WorkEmail` (unique/tenant), `PersonalEmail`, `PhoneNumber`.
   - Nhân thân & Pháp lý VN: `DateOfBirth (DateOnly?)`, `Gender` (`Male` | `Female` | `Other`), `NationalIdNumber` (CCCD 12 số), `NationalIdIssuedDate (DateOnly?)`, `NationalIdIssuedPlace`, `PersonalTaxCode` (MST cá nhân), `PermanentAddress`, `CurrentAddress`, `BankName`, `BankAccountNumber`, `BankAccountHolder`, `EmergencyContactName`, `EmergencyContactPhone`.
   - Công việc: `BranchId`, `DepartmentId`, `PositionId`, `ManagerId (Guid?)`, `AttendanceRegimeId (Guid?)`, `EmploymentType` (`FullTime` | `PartTime` | `Probation` | `Intern` | `Contractor`), `Status` (`Onboarding` | `Probation` | `Active` | `OnLeave` | `Resigned` | `Terminated`), `HireDate (DateOnly)`, `ProbationEndDate (DateOnly?)`, `OfficialDate (DateOnly?)`, `TerminationDate (DateOnly?)`, `TerminationReason`, `IsDemo (bool)`, `Revision (int)`.
5. **`HrmEmployeeDependent`** (Người phụ thuộc giảm trừ gia cảnh): `Id`, `EmployeeId`, `FullName`, `Relationship` (`Child` | `Spouse` | `Parent` | `Other`), `DateOfBirth (DateOnly?)`, `NationalIdOrBirthCertNo`, `TaxCode`, `EffectiveFrom (DateOnly)`, `EffectiveTo (DateOnly?)`, `IsApprovedForTax (bool)`.
6. **`HrmEmployeeMovement`** (Quá trình công tác / bổ nhiệm / điều chuyển): `Id`, `EmployeeId`, `MovementType` (`Onboarding` | `PassProbation` | `Transfer` | `Promotion` | `Demotion` | `Suspend` | `Resign`), `EffectiveDate (DateOnly)`, `FromDepartmentName`, `ToDepartmentName`, `FromPositionName`, `ToPositionName`, `DecisionNumber`, `Note`, `CreatedByUserId`, `CreatedAtUtc`.
7. **`HrmEmployeeDocument`**: `Id`, `EmployeeId`, `DocumentType` (`NationalId` | `Degree` | `Certificate` | `HealthCheck` | `ContractScan` | `Other`), `Title`, `FileName`, `StorageKey`, `ContentType`, `FileSizeBytes`, `ExpiryDate (DateOnly?)`, `UploadedByUserId`, `CreatedAtUtc`.

#### Nhóm 2: Tuyển dụng (Recruitment ATS + Public Careers)
8. **`HrmJobPosting`**: `Id`, `Code` (unique/tenant), `Title`, `Slug` (unique/tenant), `DepartmentId`, `PositionId`, `BranchId`, `Headcount (int)`, `EmploymentType`, `SalaryMin (decimal?)`, `SalaryMax (decimal?)`, `HideSalary (bool)`, `Description`, `Requirements`, `BenefitsText`, `Deadline (DateOnly?)`, `PublishOnCareers (bool)`, `Status` (`Draft` | `Published` | `Paused` | `Closed`), `CreatedByUserId`, `CreatedAtUtc`, `Revision`.
9. **`HrmCandidateApplication`**: `Id`, `JobPostingId`, `ApplicationCode` (`UT-yyyyMMdd-XXXX`), `FullName`, `Email`, `Phone`, `Source` (`CareersPortal` | `LinkedIn` | `Referral` | `Agency` | `Direct`), `ReferrerEmployeeId (Guid?)`, `ResumeUrl`, `CoverLetter`, `ExpectedSalary (decimal?)`, `Stage` (`Applied` | `Screening` | `Interview` | `Offer` | `Hired` | `Rejected`), `Rating (int?)`, `RejectionReason`, `HiredEmployeeId (Guid?)`, `Notes`, `CreatedAtUtc`, `Revision`.
10. **`HrmInterviewSchedule`**: `Id`, `ApplicationId`, `RoundName`, `ScheduledStartUtc`, `ScheduledEndUtc`, `Mode` (`Online` | `Onsite`), `LocationOrMeetLink`, `InterviewerEmployeeIdsJson`, `Score (decimal?)`, `Feedback`, `Recommendation` (`Pending` | `StrongHire` | `Hire` | `Hold` | `NoHire`), `CreatedAtUtc`.

#### Nhóm 3: Đánh giá Nhân sự (Performance Appraisal / KPI)
11. **`HrmReviewCycle`**: `Id`, `Code` (unique/tenant), `Name`, `CycleType` (`Probation` | `Quarterly` | `SemiAnnual` | `Annual`), `PeriodStart (DateOnly)`, `PeriodEnd (DateOnly)`, `DueDate (DateOnly)`, `Status` (`Draft` | `Open` | `Calibrating` | `Closed`), `CreatedAtUtc`.
12. **`HrmReviewTemplate`** & **`HrmReviewCriterion`**: `Id`, `Name`, `DepartmentId (Guid?)`, `Description`, `IsDefault (bool)` -> `Criteria[]`: `Title`, `Description`, `Category` (`KPI` | `Competency` | `Attitude`), `WeightPercent (decimal)` (tổng trọng số = 100%), `MaxScore (decimal)`.
13. **`HrmPerformanceReview`** & **`HrmPerformanceReviewScore`**:
    - `HrmPerformanceReview`: `Id`, `CycleId`, `EmployeeId`, `ReviewerEmployeeId (Guid?)`, `TemplateId`, `Status` (`NotStarted` | `SelfSubmitted` | `ManagerSubmitted` | `Finalized`), `SelfSummary`, `ManagerFeedback`, `SelfTotalScore (decimal?)`, `ManagerTotalScore (decimal?)`, `FinalScore (decimal?)`, `Grade` (`A+` | `A` | `B` | `C` | `D`), `RecommendedAction` (`None` | `Bonus` | `SalaryRaise` | `Promote` | `Pip` | `PassProbation`), `SubmittedAtUtc`, `FinalizedAtUtc`, `Revision`.
    - `HrmPerformanceReviewScore`: `Id`, `ReviewId`, `CriterionId`, `CriterionTitle`, `WeightPercent`, `SelfScore (decimal?)`, `SelfComment`, `ManagerScore (decimal?)`, `ManagerComment`, `WeightedScore (decimal?)`.

#### Nhóm 4: Hợp đồng & Phụ lục Hợp đồng (Contracts & Addendums)
14. **`HrmLaborContract`**: `Id`, `EmployeeId`, `ContractNumber` (unique/tenant, vd `HDLD-2026-0001`), `ContractType` (`Probation` | `FixedTerm12M` | `FixedTerm24M` | `FixedTerm36M` | `IndefiniteTerm` | `SeasonalOrService`), `SignedDate (DateOnly)`, `EffectiveFrom (DateOnly)`, `EffectiveTo (DateOnly?)`, `DepartmentId`, `PositionId`, `WorkLocation`, `BaseSalary (decimal)`, `InsuranceSalary (decimal)`, `AllowancesJson` (`[{ code, name, amount, isTaxable, isInsuranceBase }]`), `WorkingHoursPerDay (decimal)`, `Status` (`Draft` | `Active` | `Expired` | `Terminated` | `Renewed`), `PreviousContractId (Guid?)`, `FixedTermRenewalCount (int)` (cảnh báo khi ký HĐ xác định thời hạn lần thứ 3 theo Điều 20 BLLĐ 2019!), `AttachmentUrl`, `Note`, `Revision`.
15. **`HrmContractAddendum`**: `Id`, `ContractId`, `EmployeeId`, `AddendumNumber` (unique/tenant, vd `PLHD-2026-0001`), `AddendumType` (`SalaryAdjustment` | `AllowanceChange` | `PositionChange` | `TermExtension` | `WorkLocationChange` | `Other`), `SignedDate (DateOnly)`, `EffectiveFrom (DateOnly)`, `NewBaseSalary (decimal?)`, `NewInsuranceSalary (decimal?)`, `NewAllowancesJson`, `NewDepartmentId (Guid?)`, `NewPositionId (Guid?)`, `NewEffectiveTo (DateOnly?)`, `Summary`, `Status` (`Draft` | `Active` | `Superseded` | `Cancelled`), `AttachmentUrl`, `CreatedAtUtc`, `Revision`.

#### Nhóm 5: Ca làm việc, Chế độ công, Ngày nghỉ lễ, Kỳ công & Phân ca Timeline
16. **`HrmShiftDefinition`** (Danh mục ca làm việc): `Id`, `Code` (`HC`, `CA1`, `CA2`, `CA3`, `DEM`, unique/tenant), `Name`, `StartTime (TimeOnly)`, `EndTime (TimeOnly)`, `BreakStartTime (TimeOnly?)`, `BreakEndTime (TimeOnly?)`, `StandardWorkHours (decimal)`, `WorkDayUnit (decimal)` (`1.0` hoặc `0.5`), `IsOvernight (bool)`, `GraceLateMinutes (int)`, `GraceEarlyMinutes (int)`, `NightBonusStart (TimeOnly)` (`22:00`), `NightBonusEnd (TimeOnly)` (`06:00`), `ColorHex` (`#4F46E5`), `IsActive (bool)`.
17. **`HrmAttendanceRegime`** (Chế độ công): `Id`, `Code` (unique/tenant), `Name`, `WorkDaysMask` (`Mon,Tue,Wed,Thu,Fri` hoặc `Mon..SatAM`), `StandardMonthlyDaysMode` (`CalendarWorkingDays` | `FixedDays`), `FixedMonthlyDays (decimal?)` (`22` | `24` | `26`), `HalfDayThresholdHours (decimal)`, `LatePenaltyThresholdMinutes (int)`, `DeductOnMissingSinglePunch (bool)`, `DefaultShiftId (Guid?)`, `IsDefault (bool)`, `IsActive (bool)`.
18. **`HrmHolidayCalendar`** (Danh mục ngày nghỉ lễ, Tết): `Id`, `HolidayDate (DateOnly)`, `Name`, `HolidayType` (`NationalHoliday` | `CompanyHoliday` | `CompensatoryDayOff`), `PaidRatePercent (decimal)` (`100`), `OtMultiplierPercent (decimal)` (`300`), `IsRecurringAnnually (bool)`, `Note`.
19. **`HrmAttendancePeriod`** (Kỳ công): `Id`, `Code` (`KC-2026-11`, unique/tenant), `Name`, `Year (int)`, `Month (int)`, `StartDate (DateOnly)`, `EndDate (DateOnly)`, `StandardWorkDays (decimal)`, `Status` (`Open` | `Locked` | `Closed`), `LockedByUserId (Guid?)`, `LockedAtUtc (DateTime?)`, `Revision`.
20. **`HrmShiftAssignment`** (Phân công ca làm việc cho Timeline Ngày/Tháng/Năm): `Id`, `EmployeeId`, `ShiftId (Guid?)` (null nếu là ngày nghỉ tuần `RestDay`), `WorkDate (DateOnly)`, `AssignmentType` (`WorkingShift` | `RestDay` | `Holiday`), `RegimeId (Guid?)`, `Source` (`RegimeAuto` | `ManualOverride` | `RotationBatch`), `Note`, `Revision` — Index unique `(TenantId, EmployeeId, WorkDate)`.

#### Nhóm 6: Chấm công Đa phương thức (Quẹt thẻ, GPS, Wi-Fi, Khuôn mặt) & Bảng công Ngày/Tháng
21. **`HrmCheckInZone`** (Điểm GPS, Wi-Fi & Thiết bị máy quẹt thẻ): `Id`, `BranchId`, `Code` (unique/tenant), `Name`, `ZoneType` (`GpsGeofence` | `WifiNetwork` | `CardTerminal`), `Latitude (double?)`, `Longitude (double?)`, `RadiusMeters (int?)`, `WifiSsid`, `WifiBssid`, `AllowedIpCidr`, `DeviceSerialNumber`, `RequireFaceVerification (bool)`, `MinFaceConfidence (decimal)` (`0.80`), `IsActive (bool)`.
22. **`HrmEmployeeFaceProfile`** (Hồ sơ mẫu khuôn mặt): `Id`, `EmployeeId` (unique/tenant), `ReferencePhotoKey`, `DescriptorJson` (tùy chọn lưu vector/liveness metadata), `Status` (`Active` | `PendingEnroll` | `Disabled`), `EnrolledAtUtc`, `EnrolledByUserId`.
23. **`HrmAttendancePunch`** (Nhật ký quẹt thẻ & chấm công thô): `Id`, `EmployeeId`, `PunchTimeUtc (DateTime)`, `WorkDateLocal (DateOnly)`, `PunchMethod` (`CardSwipe` | `Gps` | `Wifi` | `FaceId` | `ManualCorrection`), `Direction` (`CheckIn` | `CheckOut` | `Auto`), `ZoneId (Guid?)`, `DeviceCode`, `BadgeCode`, `Latitude (double?)`, `Longitude (double?)`, `DistanceMeters (double?)`, `WifiSsid`, `WifiBssid`, `ClientIp`, `FaceConfidence (decimal?)`, `SelfieStorageKey`, `VerificationStatus` (`Valid` | `OutOfZoneWarning` | `Rejected`), `RawPayloadNote`, `CreatedAtUtc`.
24. **`HrmAttendanceCorrection`** (Đơn giải trình chấm công): `Id`, `EmployeeId`, `WorkDate (DateOnly)`, `RequestedInTime (TimeOnly?)`, `RequestedOutTime (TimeOnly?)`, `Reason`, `EvidenceUrl`, `Status` (`Pending` | `Approved` | `Rejected`), `ReviewedByUserId (Guid?)`, `ReviewNote`, `ReviewedAtUtc`, `CreatedAtUtc`, `Revision`.
25. **`HrmDailyTimesheet`** (Tổng hợp công hàng ngày): `Id`, `AttendancePeriodId`, `EmployeeId`, `WorkDate (DateOnly)`, `ShiftId (Guid?)`, `ShiftCode`, `PlannedStart (TimeOnly?)`, `PlannedEnd (TimeOnly?)`, `ActualFirstInUtc (DateTime?)`, `ActualLastOutUtc (DateTime?)`, `InMethod`, `OutMethod`, `LateMinutes (int)`, `EarlyLeaveMinutes (int)`, `ActualWorkHours (decimal)`, `PaidWorkDays (decimal)`, `PaidLeaveDays (decimal)`, `UnpaidLeaveDays (decimal)`, `BusinessTripDays (decimal)`, `HolidayDays (decimal)`, `OtHoursNormal (decimal)`, `OtHoursWeekend (decimal)`, `OtHoursHoliday (decimal)`, `NightHours (decimal)`, `DayStatus` (`Present` | `Late` | `EarlyLeave` | `HalfDay` | `OnPaidLeave` | `OnUnpaidLeave` | `BusinessTrip` | `Holiday` | `RestDay` | `Absent` | `MissingPunch`), `AnomalyNote`, `IsManualAdjusted (bool)`, `UpdatedAtUtc` — Index unique `(TenantId, EmployeeId, WorkDate)`.
26. **`HrmMonthlyTimesheetSummary`** (Bảng công tháng theo kỳ công): `Id`, `AttendancePeriodId`, `EmployeeId`, `StandardDays (decimal)`, `ActualWorkedDays (decimal)`, `PaidLeaveDays (decimal)`, `UnpaidLeaveDays (decimal)`, `HolidayPaidDays (decimal)`, `BusinessTripDays (decimal)`, `TotalPaidDays (decimal)`, `OtHours150 (decimal)`, `OtHours200 (decimal)`, `OtHours300 (decimal)`, `OtHoursNight (decimal)`, `LateCount (int)`, `LateMinutesTotal (int)`, `EarlyLeaveCount (int)`, `MissingPunchCount (int)`, `ConfirmationStatus` (`Draft` | `SentToEmployee` | `EmployeeConfirmed` | `EmployeeDisputed` | `Locked`), `EmployeeDisputeNote`, `ConfirmedAtUtc`, `Revision` — Index unique `(TenantId, AttendancePeriodId, EmployeeId)`.

#### Nhóm 7: Quản lý Phép, Kế hoạch Tăng ca & Tăng ca
27. **`HrmLeaveType`** (Danh mục các loại phép): `Id`, `Code` (`AL`, `SL`, `ML`, `WD`, `FN`, `CO`, `UL`, `BD`, unique/tenant), `Name`, `IsPaidByCompany (bool)`, `IsBhxhCovered (bool)`, `DefaultAnnualQuota (decimal)`, `AccrualMode` (`AnnualGrant` | `MonthlyAccrual` | `PerEvent` | `Unlimited`), `SeniorityStepYears (int)` (`5`), `MaxCarryOverDays (decimal)`, `AllowHalfDay (bool)`, `RequireAttachment (bool)`, `ColorHex`, `IsActive`.
28. **`HrmLeaveBalance`** (Số dư phép theo năm × nhân viên × loại phép): `Id`, `EmployeeId`, `LeaveTypeId`, `Year (int)`, `EntitledDays (decimal)`, `SeniorityBonusDays (decimal)`, `CarriedOverDays (decimal)`, `CompOffAddedDays (decimal)`, `UsedDays (decimal)`, `PendingDays (decimal)`, `AdjustedDays (decimal)`, `Revision` — Index unique `(TenantId, EmployeeId, LeaveTypeId, Year)`. (`RemainingDays = Entitled + Seniority + CarriedOver + CompOffAdded + Adjusted - Used - Pending`).
29. **`HrmLeaveRequest`**: `Id`, `RequestCode` (`NP-yyyyMMdd-XXXX`), `EmployeeId`, `LeaveTypeId`, `StartDate (DateOnly)`, `EndDate (DateOnly)`, `StartSession` (`FullDay` | `Morning` | `Afternoon`), `EndSession` (`FullDay` | `Morning` | `Afternoon`), `TotalDays (decimal)`, `Reason`, `HandoverEmployeeId (Guid?)`, `AttachmentUrl`, `Status` (`Pending` | `Approved` | `Rejected` | `Cancelled`), `ApproverEmployeeId (Guid?)`, `ReviewedByUserId (Guid?)`, `ReviewNote`, `ReviewedAtUtc`, `CreatedAtUtc`, `Revision`.
30. **`HrmOvertimeCategory`** (Danh mục OT): `Id`, `Code` (`OT_WD`, `OT_WE`, `OT_HOL`, `OT_WD_N`, `OT_WE_N`, `OT_HOL_N`, unique/tenant), `Name`, `DayKind` (`Weekday` | `Weekend` | `Holiday`), `IsNightShift (bool)`, `PayRatePercent (decimal)` (`150` / `200` / `300` / `210` / `270` / `390`), `DefaultCompensationMode` (`Cash` | `CompOff` | `Choice`), `IsActive`.
31. **`HrmOvertimePlan`** & **`HrmOvertimePlanMember`** (Kế hoạch tăng ca):
    - `HrmOvertimePlan`: `Id`, `PlanCode` (`KHOT-yyyyMMdd-XXXX`), `Title`, `DepartmentId`, `OvertimeCategoryId`, `StartDate (DateOnly)`, `EndDate (DateOnly)`, `PlannedStartTime (TimeOnly)`, `PlannedEndTime (TimeOnly)`, `EstimatedHoursPerPerson (decimal)`, `Reason`, `Status` (`Draft` | `PendingApproval` | `Approved` | `Rejected` | `Completed` | `Cancelled`), `CreatedByEmployeeId`, `ApprovedByUserId (Guid?)`, `CreatedAtUtc`, `Revision`.
    - `HrmOvertimePlanMember`: `Id`, `PlanId`, `EmployeeId`, `PlannedHours (decimal)`, `YtdOtHoursSnapshot (decimal)` (cảnh báo nếu vượt ngưỡng 200h/300h năm theo Điều 107 BLLĐ 2019!).
32. **`HrmOvertimeRequest`** (Đơn đăng ký / xác nhận tăng ca): `Id`, `RequestCode` (`OT-yyyyMMdd-XXXX`), `EmployeeId`, `OvertimePlanId (Guid?)`, `OvertimeCategoryId`, `WorkDate (DateOnly)`, `StartTime (TimeOnly)`, `EndTime (TimeOnly)`, `RequestedHours (decimal)`, `ApprovedHours (decimal?)`, `CompensationMode` (`Cash` | `CompOff`), `Reason`, `Status` (`Pending` | `Approved` | `Rejected` | `Cancelled`), `ReviewedByUserId (Guid?)`, `ReviewNote`, `ReviewedAtUtc`, `CreatedAtUtc`, `Revision`.

#### Nhóm 8: Công tác & Quản lý / Đăng ký Xe
33. **`HrmBusinessTripCategory`** (Danh mục công tác): `Id`, `Code` (unique/tenant), `Name` (`Nội địa trong ngày`, `Nội địa qua đêm`, `Nước ngoài`), `PerDiemPerDay (decimal)`, `MaxHotelPerNight (decimal)`, `RequiresVehicleOrTicket (bool)`, `AllowanceCoefficient (decimal)`, `IsActive`.
34. **`HrmBusinessTripRequest`**: `Id`, `TripCode` (`CT-yyyyMMdd-XXXX`), `EmployeeId`, `TripCategoryId`, `Destination`, `Purpose`, `StartDate (DateOnly)`, `EndDate (DateOnly)`, `TotalDays (decimal)`, `CompanionEmployeeIdsJson`, `EstimatedPerDiem (decimal)`, `AdvanceRequestedAmount (decimal)`, `TransportMode` (`CompanyCar` | `Flight` | `Train` | `PersonalVehicle` | `Other`), `LinkedVehicleBookingId (Guid?)`, `Status` (`Pending` | `Approved` | `InProgress` | `Completed` | `Rejected` | `Cancelled`), `ReviewedByUserId (Guid?)`, `ReviewNote`, `CreatedAtUtc`, `Revision`.
35. **`HrmVehicle`** (Danh mục quản lý xe): `Id`, `PlateNumber` (`51A-886.92`, unique/tenant), `Name` (`Toyota Innova Cross`), `VehicleType` (`Sedan4` | `Mpv7` | `Van16` | `Pickup`), `SeatCapacity (int)`, `BranchId`, `DriverName`, `DriverPhone`, `CurrentOdometerKm (int)`, `RegistrationExpiry (DateOnly?)`, `InsuranceExpiry (DateOnly?)`, `Status` (`Available` | `InTrip` | `Maintenance` | `Inactive`), `Note`, `Revision`.
36. **`HrmVehicleBooking`** (Đăng ký xe): `Id`, `BookingCode` (`XE-yyyyMMdd-XXXX`), `VehicleId`, `EmployeeId`, `BusinessTripId (Guid?)`, `PickupLocation`, `Destination`, `Purpose`, `PassengerCount (int)`, `StartTimeUtc (DateTime)`, `EndTimeUtc (DateTime)`, `Status` (`Pending` | `Approved` | `Dispatched` | `Completed` | `Rejected` | `Cancelled`), `StartOdometerKm (int?)`, `EndOdometerKm (int?)`, `FuelAndTollCost (decimal)`, `ApprovedByUserId (Guid?)`, `Note`, `CreatedAtUtc`, `Revision`.

#### Nhóm 9: Tính lương, Phúc lợi / Hiếu hỉ & Bảo hiểm Luật VN
37. **`HrmEmployeeCompensation`** (Cấu hình lương & phụ cấp hiện hành của NV): `Id`, `EmployeeId` (unique/tenant), `BaseSalary (decimal)`, `InsuranceSalary (decimal)`, `LunchAllowance (decimal)`, `TransportAllowance (decimal)`, `PhoneAllowance (decimal)`, `ResponsibilityAllowance (decimal)`, `OtherTaxableAllowance (decimal)`, `TaxMethod` (`Progressive5Tier` | `Flat10Percent` | `NonResident20Percent`), `SourceContractOrAddendumRef`, `EffectiveFrom (DateOnly)`, `UpdatedAtUtc`, `Revision`.
38. **`HrmBenefitPolicy`** (Danh mục Phúc lợi & Hiếu hỉ): `Id`, `Code` (`HI_CUOI`, `HI_SINH_CON`, `HIEU_TU_THAN`, `OM_NAM_VIEN`, `SINH_NHAT`, `QUOC_TE_PN`, unique/tenant), `Name`, `Category` (`WelfarePeriodic` | `Wedding` | `Newborn` | `Bereavement` | `Hospitalization` | `Hardship` | `HolidayGift`), `DefaultCashAmount (decimal)`, `InKindGiftDescription`, `ExtraPaidLeaveDays (decimal)`, `IsTaxExempt (bool)` (hiếu hỉ trong mức quy định không chịu thuế TNCN), `PayoutMethod` (`CashImmediate` | `PayrollMerged`), `IsActive`.
39. **`HrmWelfareRequest`** (Đơn đề nghị Phúc lợi / Hiếu hỉ): `Id`, `RequestCode` (`HH-yyyyMMdd-XXXX`), `EmployeeId`, `BenefitPolicyId`, `EventDate (DateOnly)`, `RelatedPersonName`, `Relationship`, `RequestedAmount (decimal)`, `ApprovedAmount (decimal?)`, `PayoutMode` (`CashImmediate` | `PayrollMerged`), `TargetPayrollPeriodId (Guid?)`, `AttachmentUrl`, `Note`, `Status` (`Pending` | `Approved` | `Disbursed` | `Rejected`), `ReviewedByUserId (Guid?)`, `ReviewedAtUtc`, `CreatedAtUtc`, `Revision`.
40. **`HrmPayrollPeriod`** (Kỳ lương): `Id`, `Code` (`KL-2026-11`, unique/tenant), `Name`, `Year (int)`, `Month (int)`, `AttendancePeriodId (Guid?)`, `PayDate (DateOnly)`, `Status` (`Open` | `Calculated` | `Approved` | `Paid` | `Locked`), `TotalEmployees (int)`, `TotalGross (decimal)`, `TotalNet (decimal)`, `TotalEmployerCost (decimal)`, `ApprovedByUserId (Guid?)`, `LockedAtUtc`, `Revision`.
41. **`HrmPayslip`** & **`HrmPayslipLine`** (Bảng lương tháng & Phiếu lương chi tiết từng NV):
    - `HrmPayslip`: `Id`, `PayrollPeriodId`, `EmployeeId`, `EmployeeCode`, `EmployeeName`, `DepartmentName`, `StandardDays (decimal)`, `PaidDays (decimal)`, `BaseSalarySnapshot (decimal)`, `ProratedBaseSalary (decimal)`, `OtPayTotal (decimal)`, `OtTaxExemptPart (decimal)`, `TaxableAllowanceTotal (decimal)`, `NonTaxableAllowanceTotal (decimal)`, `BonusAndCommission (decimal)`, `TripAndWelfareMerged (decimal)`, `GrossIncome (decimal)`, `InsuranceBaseSalary (decimal)`, `EmployeeBhxh (decimal)`, `EmployeeBhyt (decimal)`, `EmployeeBhtn (decimal)`, `EmployeeTotalInsurance (decimal)`, `PersonalDeduction (decimal)`, `DependentCount (int)`, `DependentDeduction (decimal)`, `TaxableIncome (decimal)`, `AssessableIncome (decimal)`, `PitAmount (decimal)`, `AdvanceDeduction (decimal)`, `OtherDeduction (decimal)`, `NetSalary (decimal)`, `EmployerBhxh (decimal)`, `EmployerBhyt (decimal)`, `EmployerBhtn (decimal)`, `EmployerUnionFee (decimal)`, `EmployerTotalCost (decimal)`, `PaymentStatus` (`Pending` | `Paid`), `Revision` — Index unique `(TenantId, PayrollPeriodId, EmployeeId)`.
    - `HrmPayslipLine`: `Id`, `PayslipId`, `LineType` (`Earning` | `Deduction` | `EmployerContribution` | `TaxInfo`), `Code`, `Label`, `QuantityOrRate`, `Amount (decimal)`, `IsTaxable (bool)`, `SortOrder`.
42. **`HrmStatutoryRuleConfig`** (Bảng tham số Bảo hiểm & Thuế TNCN VN theo hiệu lực ngày):
    - `Id`, `Code` (unique/tenant), `Name`, `EffectiveFrom (DateOnly)`, `EffectiveTo (DateOnly?)`, `ReferenceWage (decimal)` (`2,340,000` -> `2,530,000` từ 01/07/2026), `Region1MinWage (decimal)` (`5,310,000`), `Region2MinWage (decimal)` (`4,730,000`), `Region3MinWage (decimal)` (`4,140,000`), `Region4MinWage (decimal)` (`3,700,000`), `BhxhBhtnCapMultiplier (decimal)` (`20`), `EmployeeBhxhRate (decimal)` (`0.08m`), `EmployeeBhytRate (decimal)` (`0.015m`), `EmployeeBhtnRate (decimal)` (`0.01m`), `EmployerBhxhRetirementRate (decimal)` (`0.14m`), `EmployerBhxhSicknessMaternityRate (decimal)` (`0.03m`), `EmployerBhxhAccidentRate (decimal)` (`0.005m`), `EmployerBhytRate (decimal)` (`0.03m`), `EmployerBhtnRate (decimal)` (`0.01m`), `UnionFeeRate (decimal)` (`0.02m`), `ConvalescenceRateOfReference (decimal)` (`0.30m`), `PitPersonalDeduction (decimal)` (`15,500,000`), `PitDependentDeduction (decimal)` (`6,200,000`), `PitBracketsJson` (5 bậc 2026: `[10M:5%, 30M:10%, 60M:20%, 100M:30%, >100M:35%]` hoặc 7 bậc trước 2026), `LunchTaxExemptLimit (decimal)`.
43. **`HrmInsuranceProfile`** (Hồ sơ sổ BHXH & thẻ BHYT): `Id`, `EmployeeId` (unique/tenant), `SocialInsuranceBookNo`, `SocialInsuranceCode`, `HealthInsuranceCardNo`, `MedicalFacilityCode`, `MedicalFacilityName`, `InsuranceRegion (int)`, `CurrentInsuranceSalary (decimal)`, `ParticipationStatus` (`NotEnrolled` | `Participating` | `SuspendedMaternity` | `SuspendedSick` | `SuspendedUnpaid` | `Stopped`), `TotalParticipationMonths (int)`, `LastDeclarationDate (DateOnly?)`, `Revision`.
44. **`HrmInsuranceDeclaration`** (Biến động tăng/giảm/điều chỉnh BHXH — D02-LT): `Id`, `DeclarationCode` (`BH-yyyyMM-XXXX`), `EmployeeId`, `Year (int)`, `Month (int)`, `ActionType` (`IncreaseNew` | `IncreaseReturnFromLeave` | `DecreaseResign` | `DecreaseMaternity` | `DecreaseUnpaid14Days` | `SalaryAdjustment`), `EffectiveDate (DateOnly)`, `OldSalary (decimal)`, `NewSalary (decimal)`, `Reason`, `Status` (`Draft` | `Submitted` | `Accepted` | `Rejected`), `SubmissionDate (DateOnly?)`, `Note`, `Revision`.
45. **`HrmMonthlyInsuranceContribution`** (Bảng đối chiếu đóng BHXH/BHYT/BHTN/KPCĐ hàng tháng): `Id`, `Year (int)`, `Month (int)`, `EmployeeId`, `RawInsuranceSalary (decimal)`, `BhxhBhtnCappedBase (decimal)`, `BhtnCappedBase (decimal)`, `EmployeeBhxh (decimal)`, `EmployeeBhyt (decimal)`, `EmployeeBhtn (decimal)`, `EmployerBhxh (decimal)`, `EmployerBhyt (decimal)`, `EmployerBhtn (decimal)`, `EmployerUnionFee (decimal)`, `AdjustmentArrears (decimal)`, `Status` (`Open` | `Locked`) — Index unique `(TenantId, Year, Month, EmployeeId)`.
46. **`HrmInsuranceBenefitClaim`** (Hồ sơ hưởng chế độ BHXH: Ốm đau, Thai sản, Dưỡng sức — 01B-HSB / C70a-HD): `Id`, `ClaimCode` (`CD-yyyyMMdd-XXXX`), `EmployeeId`, `BenefitType` (`SicknessShortTerm` | `SicknessHalfDay` | `SicknessLongTerm` | `ChildSickness` | `MaternityPrenatal` | `MaternityChildbirth` | `MaternityPaternity` | `ConvalescencePostSick` | `ConvalescencePostMaternity`), `StartDate (DateOnly)`, `EndDate (DateOnly)`, `ClaimDays (decimal)` (hỗ trợ `0.5` ngày cho ốm đau nửa ngày theo Luật BHXH 2024!), `ChildCount (int)`, `IsSurgeryOrCSection (bool)`, `ReferenceBaseSalary (decimal)`, `CalculatedBenefitAmount (decimal)`, `LumpSumAllowanceAmount (decimal)` (trợ cấp 1 lần `2 × Mức tham chiếu` khi sinh con!), `DocumentCode`, `Status` (`Draft` | `SubmittedToBhxh` | `Approved` | `Disbursed` | `Rejected`), `Note`, `Revision`.
47. **`HrmAnnouncement`** & **`HrmScheduleEvent`** (Dành cho cột phải Dashboard Pagedone Evolved):
    - `HrmAnnouncement`: `Id`, `Title`, `Summary`, `Category` (`General` | `Policy` | `Recruitment` | `Event` | `Welfare`), `SeverityDot` (`emerald` | `red` | `amber` | `indigo`), `AuthorEmployeeId`, `PublishedAtUtc`, `IsPinned (bool)`.
    - `HrmScheduleEvent`: `Id`, `Title`, `Description`, `Priority` (`Critical` | `Urgent` | `Routine`), `EventDate (DateOnly)`, `StartTime (TimeOnly)`, `EndTime (TimeOnly)`, `AssigneeEmployeeId`, `RelatedEntityType`, `RelatedEntityId`.

### 2.2. Nghiệp vụ & Công thức Chuẩn Pháp luật Việt Nam (Domain Calculators độc lập để Unit Test)

Đặt tại `BE/src/Application/Services/Hrm/` (hoặc `BE/src/Domain/Services/Hrm/`), thuần C# không phụ thuộc EF để test cực nhanh và chính xác:

1. **`HrmPayrollCalculator.cs`**:
   - **Đơn giá giờ chuẩn**: `HourlyRate = (BaseSalary + 공_allowances) / (StandardDays * StandardHoursPerDay)`.
   - **Tăng ca theo Điều 98 BLLĐ 2019**:
     - Ngày thường `150%`, ngày nghỉ hàng tuần `200%`, ngày lễ Tết `300%`.
     - Làm ban đêm (`22:00–06:00`) cộng thêm `30%`; OT ban đêm cộng thêm `20%` trên đơn giá giờ ban ngày -> tổng `200%`/`210%` (thường đêm), `270%` (cuối tuần đêm), `390%` (lễ đêm).
     - **Tách phần OT miễn thuế TNCN**: Với mọi giờ OT, phần `100% × HourlyRate` là thu nhập chịu thuế; phần chênh vượt `(PayRatePercent - 100)% × HourlyRate` được đánh dấu `OtTaxExemptPart` (miễn thuế TNCN theo quy định).
   - **Thuế TNCN 2026 (Luật Thuế TNCN 109/2025/QH15 & NQ 110/2025/UBTVQH15)**:
     - Đọc từ `HrmStatutoryRuleConfig` hiệu lực tại `PayrollPeriod.PayDate`:
       - Giảm trừ bản thân: **`15,500,000 đ/tháng`**
       - Giảm trừ người phụ thuộc: **`6,200,000 đ/tháng/NPT`** (đếm số `HrmEmployeeDependent` có `IsApprovedForTax == true` và giao với kỳ lương).
       - Biểu thuế lũy tiến **5 bậc (áp dụng từ 01/01/2026)**:
         - Bậc 1: đến `10,000,000 đ` -> `5%`
         - Bậc 2: trên `10,000,000` đến `30,000,000 đ` -> `10%`
         - Bậc 3: trên `30,000,000` đến `60,000,000 đ` -> `20%`
         - Bậc 4: trên `60,000,000` đến `100,000,000 đ` -> `30%`
         - Bậc 5: trên `100,000,000 đ` -> `35%`
       - Thử việc / vãng lai (`TaxMethod == "Flat10Percent"` và thu nhập từ `2,000,000 đ`/lần trở lên): khấu trừ `10%`.
   - Làm tròn VND chuẩn (`Math.Round(..., 0, MidpointRounding.AwayFromZero)`).

2. **`HrmInsuranceCalculator.cs`** (Luật BHXH 41/2024/QH15 + NĐ 293/2025 + NĐ 161/2026):
   - **Mức tham chiếu & Trần đóng (từ 01/07/2026)**:
     - `ReferenceWage = 2,530,000 đ` -> Trần BHXH & BHYT = `20 × 2,530,000 = 50,600,000 đ`.
     - `RegionMinWage` theo `HrmBranch.InsuranceRegion` (từ 01/01/2026): Vùng I `5,310,000`, II `4,730,000`, III `4,140,000`, IV `3,700,000` -> Trần BHTN = `20 × RegionMinWage` (Vùng I = `106,200,000 đ`).
     - Mức sàn đóng không thấp hơn lương tối thiểu vùng của chi nhánh!
   - **Tỷ lệ đóng**:
     - NLĐ (`10.5%`): `BHXH 8.0%` + `BHYT 1.5%` + `BHTN 1.0%`.
     - NSDLĐ (`21.5%`): `BHXH 17.5%` (`14%` hưu trí tử tuất + `3%` ốm đau thai sản + `0.5%` TNLĐ-BNN) + `BHYT 3.0%` + `BHTN 1.0%`.
     - Kinh phí Công đoàn (`2.0%` doanh nghiệp đóng trên quỹ lương BHXH).
   - **Quy tắc 14 ngày không hưởng lương**: Trong `HrmMonthlyTimesheetSummary`, nếu `UnpaidLeaveDays + SicknessDays >= 14` ngày làm việc trong tháng, engine tự động gắn cờ gợi ý lập `HrmInsuranceDeclaration (DecreaseUnpaid14Days)` và tạm ngưng khấu trừ BH tháng đó (hoặc theo cấu hình giữ BHYT).
   - **Tính trợ cấp chế độ BHXH**:
     - **Ốm đau (gồm nửa ngày)**: `Benefit = Math.Round((AvgPrevMonthInsuranceSalary / 24m) * 0.75m * ClaimDays, 0)` (với `ClaimDays` hỗ trợ `0.5` ngày).
     - **Thai sản sinh con**: `MonthlyBenefit = Avg6MonthsInsuranceSalary * 6` (sinh đôi+ thêm 1 tháng mỗi con từ con thứ 2) + `LumpSum = 2 * ReferenceWage * ChildCount` (`5,060,000 đ/con` từ 07/2026).
     - **Dưỡng sức phục hồi sức khỏe**: `30% × ReferenceWage × ApprovedDays` (`759,000 đ/ngày` từ 07/2026; tối đa `5` ngày thường / `7` ngày phẫu thuật / `10` ngày bệnh dài ngày hoặc sinh đôi trở lên).

3. **`HrmAttendanceCalculator.cs`**:
   - Tính khoảng cách Haversine giữa `(Punch.Lat, Punch.Lng)` và `(Zone.Lat, Zone.Lng)` <= `Zone.RadiusMeters`.
   - Đối chiếu Wi-Fi SSID/BSSID hoặc Client IP với `HrmCheckInZone`.
   - Ghép cặp `FirstIn` / `LastOut`, áp `GraceLateMinutes` / `GraceEarlyMinutes`, kết hợp đơn nghỉ phép (`LeaveRequest`), đơn OT (`OvertimeRequest`), đơn công tác (`BusinessTripRequest`), ngày lễ (`HolidayCalendar`) -> xuất `HrmDailyTimesheet` và `HrmMonthlyTimesheetSummary`.
   - Kiểm tra trần OT hợp pháp: `<= 40 giờ/tháng`, `<= 200 giờ/năm` (hoặc `300 giờ/năm` nếu đánh dấu ngành đặc thù) và trả cảnh báo rõ ràng trên `HrmOvertimePlan` & `HrmOvertimeRequest`.

### 2.3. Concurrency, An toàn Giao dịch, Quy chuẩn Store & Phân quyền API (`BE/src/Presentation/APIs/Hrm/`)
- **Quy chuẩn `HrmStore` (`BE/src/Persistence/Repositories/Hrm/HrmStore.*.cs`)**:
  - Inject `(ApplicationDbContext database, IRequestActor actor, ITenantContext scope, TimeProvider time)` giống `VirtualFitStore.cs` & `TravelStore.cs`.
  - Mọi thao tác ghi đi qua helper `WriteAsync<T>(..., requireAdmin = true)` kiểm tra `scope.TenantId`, `scope.AppKey == "hrm"`, mở `CreateExecutionStrategy()`, `BeginTransactionAsync()`, khóa `pg_advisory_xact_lock(hashtextextended(tenantId + ":hrm", 0))`, gọi `Own(entity)` (`entity.AssignTenant(database.CurrentTenantId)`), và bắt `DbUpdateConcurrencyException` / `PostgresException (23505)` -> trả `Result.Failure<T>(new Error("Hrm.Conflict", ...))`.
  - Múi giờ Việt Nam đa nền tảng (Windows + Linux Docker): dùng helper `ResolveVnTimeZone()` thử `"Asia/Ho_Chi_Minh"` trước, fallback `"SE Asia Standard Time"` để quy đổi `PunchTimeUtc` sang `WorkDateLocal` & giờ vào/ra ca chính xác trên mọi môi trường.
- **Khóa giao dịch & `pg_advisory_xact_lock` bắt buộc**:
  1. **Đăng ký xe (`HrmVehicleBooking`)**: khóa theo `TenantId + VehicleId`, kiểm tra trùng khung `[StartTimeUtc, EndTimeUtc)` với mọi booking `Approved`/`Dispatched` để tuyệt đối không đặt trùng 1 xe cùng giờ!
  2. **Duyệt đơn nghỉ phép (`HrmLeaveRequest`)**: khóa theo `TenantId + EmployeeId + Year`, kiểm tra `RemainingDays >= TotalDays` trước khi trừ sang `UsedDays`, và cộng hoàn lại khi hủy đơn.
  3. **Chốt kỳ công (`LockAttendancePeriod`) & Chốt kỳ lương (`Approve/LockPayrollPeriod`)**: khóa theo `PeriodId`, đảm bảo kỳ lương sau khi `Locked` là bất biến (immutable).
  4. **Kiểm tra `ExpectedRevision`**: mọi API cập nhật hồ sơ, hợp đồng, duyệt đơn, chốt bảng công/lương đều trả `409 Conflict` nếu stale.
- **Tổ chức File Contracts & Handlers**:
  - `BE/src/Contract/Services/V1/Hrm/{Dashboard,Organization,Recruitment,Appraisal,Contracts,Attendance,LeaveAndOvertime,TripsAndVehicles,PayrollAndWelfare,Insurance}/` -> **Chỉ 3 file `Command.cs`, `Query.cs`, `Response.cs`** mỗi nhóm!
  - `BE/src/Application/UseCases/V1/{Commands,Queries}/Hrm/<Nhóm>/` -> Handler (`*Handler.cs`) + `Validators/*Validator.cs`.
  - `BE/src/Presentation/APIs/Hrm/`:
    - `HrmPublicCareersApi.cs` (`/api/v1/hrm/careers/...` — `AllowAnonymous`)
    - `HrmEmployeeSelfServiceApi.cs` (`/api/v1/hrm/me/...` — `RequireAuthorization()`, luôn lọc theo `Employee.UserId == actor.UserId`!)
    - `HrmOrganizationApi.cs` (`/api/v1/hrm/admin/org/...` & `/admin/employees/...` — `AdminOnly`)
    - `HrmRecruitmentAndAppraisalApi.cs` (`/api/v1/hrm/admin/recruitment/...`, `/admin/appraisals/...` — `AdminOnly`)
    - `HrmContractsApi.cs` (`/api/v1/hrm/admin/contracts/...` — `AdminOnly`)
    - `HrmAttendanceAndTimelineApi.cs` (`/api/v1/hrm/admin/attendance/...`, `/admin/timeline/...`, `/admin/shifts/...` — `AdminOnly`)
    - `HrmLeaveOtAndTripsApi.cs` (`/api/v1/hrm/admin/leaves/...`, `/admin/overtime/...`, `/admin/trips/...`, `/admin/vehicles/...` — `AdminOnly`)
    - `HrmPayrollAndWelfareApi.cs` (`/api/v1/hrm/admin/payroll/...`, `/admin/welfare/...` — `AdminOnly`)
    - `HrmInsuranceApi.cs` (`/api/v1/hrm/admin/insurance/...` — `AdminOnly`)
    - `HrmDashboardApi.cs` (`/api/v1/hrm/admin/dashboard/...` — `AdminOnly`)
    - `HrmResponse.cs`: Mapping chuẩn `Result<T>` sang HTTP 200/201/400/403/404/409 giống `VirtualFitResponse.cs`.

#### Bảng Matrix API Endpoints Chính (Prefix `/api/v1/hrm` -> qua Gateway `/t/{tenantKey}/api/v1/hrm`)

| Nhóm API | Route & Method | Auth | Nghiệp vụ & CQRS |
|---|---|---|---|
| **Public Careers** | `GET /careers/jobs`, `GET /careers/jobs/{slug}`, `POST /careers/apply` | `AllowAnonymous` | Tin tuyển dụng bật `PublishOnCareers` + Nộp CV tạo `HrmCandidateApplication` (`RateLimit: hrm-careers`). |
| **ESS Cá nhân** | `GET /me/overview`, `GET /me/schedule?mode=day\|week\|month\|year&date=...`, `GET /me/payslips`, `GET /me/payslips/{id}`, `GET /me/insurance` | `RequireAuthorization` | Tổng quan ca hôm nay, số dư phép, timeline cá nhân, phiếu lương & sổ BHXH của đúng `actor.UserId`. |
| **ESS Chấm công & Đơn** | `POST /me/punches` (`hrm-punch`), `POST /me/corrections`, `POST /me/timesheets/{periodId}/confirm`, `POST /me/leave-requests`, `POST /me/overtime-requests`, `POST /me/trips`, `POST /me/vehicle-bookings`, `POST /me/welfare-claims`, `POST /me/insurance-claims` | `RequireAuthorization` | Chấm công GPS/Wi-Fi/Khuôn mặt, giải trình công, xác nhận bảng công tháng, gửi các loại đơn & kiểm tra sở hữu `Employee.UserId`. |
| **Dashboard HR** | `GET /admin/dashboard?chartScope=week\|prev`, `POST /admin/announcements`, `POST /admin/schedule-events` | `AdminOnly` | 4 KPI thực tế, chart 7 ngày (Đúng giờ / Phép-CT / Muộn-OT), bảng trạng thái hôm nay, việc cần duyệt, bảng tin. |
| **Tổ chức & Nhân sự** | `GET/POST/PUT /admin/org/{branches\|departments\|positions}`, `GET/POST/PUT /admin/employees`, `GET /admin/employees/{id}`, `POST /admin/employees/{id}/{dependents\|movements\|documents\|face-enroll}` | `AdminOnly` | CRUD cơ cấu 3 cấp, hồ sơ 360°, gắn `UserId` thành viên OnePortal, người phụ thuộc thuế, mẫu khuôn mặt. |
| **Tuyển dụng & KPI** | `GET/POST/PUT /admin/recruitment/jobs`, `GET /admin/recruitment/applications`, `PUT /admin/recruitment/applications/{id}/stage`, `POST /admin/recruitment/applications/{id}/hire`, `POST/GET /admin/recruitment/interviews`, `GET/POST/PUT /admin/appraisals/{cycles\|templates\|reviews}` | `AdminOnly` | Kanban pipeline, đặt lịch PV, nút `Hire` tạo `HrmEmployee` + HĐ thử việc; mở kỳ KPI & hiệu chuẩn điểm. |
| **Hợp đồng & Phụ lục** | `GET/POST/PUT /admin/contracts`, `GET /admin/contracts/expiring?days=30`, `POST/PUT /admin/contracts/{id}/addendums`, `PUT /admin/contracts/addendums/{id}/activate` | `AdminOnly` | Cảnh báo HĐ hết hạn 30/15/7 ngày, cảnh báo HĐ XĐTH lần 3, kích hoạt phụ lục tự cập nhật `HrmEmployeeCompensation` & `HrmInsuranceProfile`. |
| **Ca, Timeline & Chấm công** | `GET/POST/PUT /admin/shifts/{definitions\|regimes\|holidays\|zones}`, `GET /admin/timeline?mode=day\|week\|month\|year&anchorDate=...&departmentId=...`, `POST /admin/timeline/assign-batch`, `POST /admin/attendance/import-punches`, `POST /admin/attendance/periods`, `POST /admin/attendance/periods/{id}/recalculate`, `PUT /admin/attendance/periods/{id}/lock`, `PUT /admin/attendance/corrections/{id}/review`, `GET /admin/attendance/daily`, `GET /admin/attendance/monthly` | `AdminOnly` | Đủ 4 view Timeline, phân ca hàng loạt, import máy quẹt thẻ CSV/JSON, tính lại bảng công ngày/tháng, khóa kỳ công. |
| **Phép, OT, Công tác & Xe** | `GET/POST/PUT /admin/leaves/{types\|balances}`, `PUT /admin/leaves/requests/{id}/review`, `GET/POST/PUT /admin/overtime/{categories\|plans}`, `PUT /admin/overtime/plans/{id}/review`, `PUT /admin/overtime/requests/{id}/review`, `GET/POST/PUT /admin/trips/categories`, `PUT /admin/trips/{id}/review`, `GET/POST/PUT /admin/vehicles`, `GET /admin/vehicles/timeline`, `PUT /admin/vehicles/bookings/{id}/review` | `AdminOnly` | Tính phép thâm niên, kiểm tra trần OT 40h/tháng & 200h/năm, điều phối xe kèm khóa chống trùng lịch `pg_advisory_xact_lock`. |
| **Lương & Phúc lợi Hiếu hỉ** | `GET/POST/PUT /admin/welfare/{policies\|claims}`, `PUT /admin/welfare/claims/{id}/review`, `GET/POST /admin/payroll/periods`, `POST /admin/payroll/periods/{id}/calculate`, `PUT /admin/payroll/periods/{id}/{approve\|mark-paid\|lock}`, `GET /admin/payroll/periods/{id}/payslips`, `PUT /admin/payroll/compensations/{employeeId}` | `AdminOnly` | Chạy bảng lương liên kết kỳ công, tách OT miễn thuế, áp biểu thuế 5 bậc 2026, gộp chi hiếu hỉ/công tác phí, xuất bảng lương. |
| **Bảo hiểm Luật VN** | `GET/POST/PUT /admin/insurance/statutory-rules`, `GET/PUT /admin/insurance/profiles`, `GET/POST/PUT /admin/insurance/declarations`, `POST /admin/insurance/declarations/suggest-14days`, `GET/POST /admin/insurance/monthly-contributions`, `GET/POST/PUT /admin/insurance/claims` | `AdminOnly` | Tham số 2026 (`2.53M`, trần `50.6M`, vùng `5.31M`), tự gợi ý D02-LT theo quy tắc 14 ngày, tính ốm đau nửa ngày/thai sản/dưỡng sức `759k/ngày`. |

### 2.4. Foundation Seed Việt Nam Đầy đủ (`BE/src/Persistence/Initialization/HrmFoundationSeed.cs`)
- `AppKey => "hrm"`, `Key => "foundation"`, `Version => 1`.
- Khi bật app `hrm` cho bất kỳ workspace nào (kể cả tenant mới tạo trong `FE_Tenant`), tự động seed idempotent:
  - **2 Chi nhánh**: Trụ sở TP.HCM (Vùng I, tọa độ mẫu Q.1, bán kính 150m, Wi-Fi `OnePortal-HQ`), Chi nhánh Đà Nẵng (Vùng II).
  - **5 Phòng ban**: Ban Giám đốc, Kỹ thuật & Sản phẩm, Kinh doanh & Tăng trưởng, Nhân sự & Hành chính, Tài chính & Kế toán.
  - **12 Nhân viên mẫu** gắn ảnh avatar vector/local sạch trong `/assets/hrm/avatars/` (0 phụ thuộc URL ngoài dễ vỡ!), có cấu trúc quản lý rõ ràng, **người phụ thuộc giảm trừ gia cảnh**, lịch sử bổ nhiệm. (Nhân viên đầu tiên có thể map linh hoạt theo email admin workspace nếu tồn tại, hoặc tách biệt với tài khoản mẫu để đảm bảo an toàn tenant).
  - **4 Tin tuyển dụng** đang mở trên `/careers` + **6 Ứng viên** trải đều các cột Kanban (`Applied`, `Screening`, `Interview`, `Offer`, `Hired`).
  - **1 Kỳ đánh giá KPI Q4/2026** kèm mẫu tiêu chí 100% trọng số và phiếu đánh giá đang chấm.
  - **12 Hợp đồng lao động** (gồm thử việc, 12 tháng, không xác định thời hạn, trong đó có 2 HĐ cố ý sắp hết hạn trong 15 ngày tới để hiển thị cảnh báo thật trên Dashboard!) + **4 Phụ lục điều chỉnh lương**.
  - **5 Ca làm việc** (`HC` 08:00–17:30, `CA1` 06:00–14:00, `CA2` 14:00–22:00, `CA3` 22:00–06:00 ca đêm, `FLEX` 09:00–18:30), **2 Chế độ công**, **Ngày lễ VN 2026**, **Kỳ công tháng hiện tại + Phân ca mẫu trọn tháng & 12 tháng 2026** (để view Ngày/Tháng/Năm có dữ liệu dày đẹp ngay lập tức!).
  - **3 Điểm chấm công** (`GPS HQ`, `WiFi Văn phòng`, `Máy thẻ Sảnh A`), **nhật ký quẹt thẻ 7 ngày gần nhất** (tạo dữ liệu thật cho biểu đồ Stacked Bar 7 ngày trên Dashboard!).
  - **8 Loại phép chuẩn VN**, **6 Loại OT chuẩn BLLĐ**, **1 Kế hoạch OT**, **3 Danh mục công tác**, **3 Xe công ty** (`51A-886.92 Innova`, `51G-402.18 Carnival`, `51H-219.04 Accent`) + **2 Lịch đặt xe**, **5 Chính sách phúc lợi & hiếu hỉ** + **2 Đơn hiếu hỉ mẫu**.
  - **2 Bộ tham số Luật VN** (`2025` cũ và `2026` hiệu lực `01/07/2026` với mức tham chiếu `2,530,000đ`, trần BHXH `50,600,000đ`, LTT vùng `5,310,000đ`, giảm trừ gia cảnh `15,500,000đ` / `6,200,000đ`, biểu thuế TNCN 5 bậc!), **1 Kỳ lương đã tính hoàn chỉnh**, **12 Hồ sơ BHXH**, **2 Biến động D02-LT**, **2 Hồ sơ hưởng chế độ ốm đau nửa ngày & thai sản**.

---

## 3. KIẾN TRÚC FRONTEND MỚI `FE_Hrm/` (DEV PORT `5181`)

### 3.1. Cấu trúc Project & Ranh giới Kiến trúc OnePortal
- Khởi tạo `FE_Hrm/` (React 19 + Vite 6 + Tailwind CSS 3 + `lucide-react` + `@oneportal/uiverse-ui` + `@fontsource-variable/be-vietnam-pro` + `@fontsource-variable/inter` + `@fontsource-variable/jetbrains-mono` + `vitest` + `@testing-library/react`).
- `FE_Hrm/vite.config.js`: `port: 5181`, `strictPort: true`, proxy `^/t/[^/]+/api/` và `/api` tới `http://127.0.0.1:54612`.
- `FE_Hrm/vercel.json`: cấu hình `Content-Security-Policy: frame-ancestors https://oneportal-workspace.vercel.app` & SPA rewrites giống `FE_PhotoPrint/vercel.json`.
- `FE_Hrm/src/utils/tenantScope.js` & `FE_Hrm/src/api/axios.js`: bắt buộc triển khai chuẩn `scopeRequest` & `assertCurrentScope` (copy convention từ `FE_VirtualFit`) để pass `scripts/verify-frontend-architecture.mjs`.
- `FE_Hrm/src/utils/portalNavigation.js`: gọi `window.parent.postMessage({ type: 'oneportal:navigation', ... })` khi chuyển route trong `/admin/...` để thanh URL của `FE_Portal` đồng bộ mượt mà.
- **Asset nội bộ (`FE_Hrm/public/assets/hrm/`)**: Tạo bộ SVG/PNG avatar minh họa chuẩn sạch & template logo tối giản trong `public/assets/hrm/`, tuyệt đối không hotlink ảnh bên ngoài.

### 3.2. Bản đồ Đường dẫn (3 Không gian thống nhất nhưng tách quyền rõ)
1. **Không gian Đăng nhập & Điều hướng gốc**:
   - `/login` — Đăng nhập OnePortal (`email`, `password`), tự động nhận diện quyền `Admin` hay `User`: nếu là `Admin` mặc định vào `/admin`, nếu là nhân viên (`User`) mặc định vào `/me`.
2. **Không gian Trang Tuyển dụng Công khai (`/careers`)**:
   - `/careers` & `/careers/:slug` — Trang tuyển dụng hiện đại của doanh nghiệp (hiển thị văn hóa, phúc lợi, danh sách vị trí đang mở, lọc phòng ban/chi nhánh, form **Nộp hồ sơ ứng tuyển trực tuyến** đẩy thẳng vào Pipeline tuyển dụng của HR).
3. **Không gian Cổng Nhân viên ESS (`/`, `/me/...`)** *(cho mọi thành viên trong tenant)*:
   - `/` hoặc `/me` — Tổng quan cá nhân (Ca hôm nay, trạng thái chấm công, số dư phép năm còn lại, phiếu lương gần nhất, thông báo hiếu hỉ).
   - `/me/check-in` — **Trạm Chấm công Thông minh (GPS Geofence + Wi-Fi + Camera Khuôn mặt WebRTC + Lịch sử quẹt thẻ hôm nay + Giải trình công)**.
   - `/me/schedule` — **Timeline Ca làm việc cá nhân** (xem theo Ngày / Tháng / Năm) & Xác nhận bảng công tháng.
   - `/me/requests` — Gửi & theo dõi đơn: Nghỉ phép, Tăng ca (OT), Công tác, Đăng ký xe công ty, Đề xuất Phúc lợi / Hiếu hỉ, Khai báo chế độ BHXH.
   - `/me/payslips` — Xem & in Phiếu lương hàng tháng (`@media print` chuẩn A4/A5), xem quá trình đóng BHXH cá nhân.
4. **Không gian Quản trị Nhân sự HR Admin (`/admin/...`)** *(bảo vệ bởi `WorkspaceGate`, nhúng trong `FE_Portal`)*:
   - `/admin` — **Executive HR Dashboard (Pagedone Evolved)**
   - `/admin/employees` & `/admin/employees/:id` — **Nhân sự 360° & Cơ cấu Tổ chức** (Tab: Danh sách nhân sự / Sơ đồ cây phòng ban & chi nhánh / Hồ sơ chi tiết 360°: Lý lịch, Người phụ thuộc, Tài liệu, Hợp đồng, Công, Lương, Bảo hiểm)
   - `/admin/recruitment` — **Tuyển dụng ATS** (Tin tuyển dụng + Bảng Kanban Pipeline kéo/chuyển giai đoạn + Lịch phỏng vấn + Nút *Chuyển thành Nhân viên*)
   - `/admin/appraisals` — **Đánh giá Nhân sự & KPI** (Kỳ đánh giá + Bộ tiêu chí trọng số + Chấm điểm 2 chiều & Hiệu chuẩn)
   - `/admin/contracts` — **Hợp đồng & Phụ lục Hợp đồng** (Quản lý HĐLĐ, Phụ lục điều chỉnh lương/chức danh, Cảnh báo hết hạn 30/15/7 ngày, In mẫu hợp đồng)
   - `/admin/timeline` — **Timeline Ca làm việc Đa góc nhìn (Ngày / Tuần / Tháng / Năm)** & Phân ca hàng loạt
   - `/admin/attendance` — **Chấm công & Kỳ công** (Dữ liệu quẹt thẻ thô, Import máy chấm công, Kiểm tra GPS/WiFi/Ảnh khuôn mặt, Duyệt giải trình, Tổng hợp công hàng ngày, Bảng công tháng & Chốt kỳ công)
   - `/admin/leaves-overtime` — **Phép & Tăng ca** (Quỹ phép toàn công ty, Duyệt đơn nghỉ phép, Kế hoạch tăng ca + Cảnh báo trần giờ OT, Duyệt đơn OT)
   - `/admin/trips-vehicles` — **Công tác & Điều phối Xe** (Đơn công tác, Lịch sử dụng xe dạng timeline không cho trùng lịch, Danh mục xe & đăng kiểm)
   - `/admin/payroll` — **Tính lương & Kỳ lương** (Chọn kỳ lương liên kết kỳ công -> Chạy tính lương tự động -> Soát từng cột Gross/BH/TNCN 5 bậc 2026/Net -> Chốt & Xuất file chi ngân hàng + Phiếu lương hàng loạt)
   - `/admin/welfare` — **Phúc lợi & Hiếu hỉ** (Danh mục chế độ hiếu hỉ/thăm hỏi, Duyệt chi tiền mặt hoặc gộp kỳ lương)
   - `/admin/insurance` — **Bảo hiểm Luật Việt Nam** (Tổng quan 32% + KPCĐ 2%, Biến động D02-LT Tăng/Giảm/Điều chỉnh lương, Bảng đóng hàng tháng, Hồ sơ giải quyết ốm đau nửa ngày/thai sản/dưỡng sức)
   - `/admin/catalogs` — **Danh mục & Tham số Luật định** (8 tab gọn trong 1 trang: Ca làm việc, Chế độ công, Ngày lễ Tết, Loại phép, Danh mục OT, Danh mục công tác, Điểm chấm công GPS/Wi-Fi/Máy thẻ, Tham số Luật BHXH & Thuế TNCN theo hiệu lực ngày).

### 3.3. Thiết kế Chi tiết các Màn hình Trọng tâm (Khác biệt & "Lung linh" vượt chuẩn)

1. **Shell điều hướng `AdminLayout.jsx` (Kế thừa & Nâng cấp Pagedone)**:
   - Sidebar trái hỗ trợ **2 trạng thái mượt**: Mở rộng `256px` (hiện icon + nhãn + badge số đơn chờ duyệt) <-> Thu gọn `72px` icon-rail (hiện icon + tooltip khi hover) — nút tròn `>` ở mép phải sidebar như Pagedone hoạt động thật và lưu lựa chọn!
   - Trên mobile (`< 900px`): chuyển thành Off-canvas Drawer trượt êm + bottom quick bar không che nội dung, root giữ `html, body { overflow-x: clip; }`.
   - **Command Palette (`Ctrl+K` / `⌘K`)** mở `<dialog>` giữa màn hình cho phép gõ tìm nhanh nhân viên, mã NV, hoặc nhảy tới bất kỳ phân hệ nào trong 1 giây.

2. **Dashboard Tổng quan (`/admin`) — Pagedone Evolved**:
   - **Header bar**: Tiêu đề `"Tổng quan Nhân sự · Kỳ 11/2026"` + pill trạng thái `"Kỳ công đang mở · Lương dự kiến 05/12"` + nút phụ **`Chấm công nhanh`** + nút chính **`+ Thêm nhân sự`** (mở Drawer tạo nhanh nhân viên & hợp đồng!).
   - **Khối Top-Left**:
     - **Lưới KPI 2×2** có icon tile pastel tinh tế + số lớn `tabular-nums` + badge tăng/giảm so với tháng trước:
       1. *Nhân sự đang làm việc* (`12` / tổng headcount thực từ API)
       2. *Hợp đồng sắp hết hạn (30 ngày)* (bấm vào lọc thẳng sang danh sách gia hạn)
       3. *Nghỉ phép & Công tác hôm nay*
       4. *Hồ sơ ứng viên đang xử lý*
     - **Biểu đồ `Theo dõi chuyên cần 7 ngày` (`Employee Attendance Tracker`)**: Cột xếp chồng bo tròn (`border-radius: 6px`), 3 màu thanh lịch từ Pagedone (`#2563EB` Đúng giờ · `#0EA5E9` Công tác/Phép · `#F59E0B` Đi muộn/OT), hỗ trợ chuyển filter **`7 ngày gần đây` / `Tháng này` / `Theo phòng ban`**, hover cột hiện **Tooltip kính mờ** hiển thị con số chính xác từng nhóm!
   - **Khối Bottom-Left — Bảng `Trạng thái Nhân sự hôm nay`**:
     - Ô tìm kiếm tức thì + Filter `Phòng ban` & `Trạng thái`.
     - Bảng semantic chuẩn accessibility (`<caption>`, `<thead>`, sticky header & sticky column đầu, sắp xếp bằng `<button>` trong `<th>` với `aria-sort`), hàng nhân viên có avatar, tên + email/chức danh, phòng ban, ca hôm nay (`HC 08:00–17:30`), giờ vào (`07:56`), badge trạng thái, menu `⋮` (`Xem hồ sơ 360°`, `Chấm công tháng`, `Hợp đồng`, `Phụ lục lương`).
   - **Khối Right Column**:
     - **Thẻ `Lịch trình & Việc cần duyệt hôm nay`**: Các thẻ có vạch dọc trái theo mức ưu tiên (`Khẩn` đỏ: HĐ hết hạn/Đơn OT gấp; `Ưu tiên` hổ phách: Duyệt đơn phép/xe; `Thường nhật` xanh ngọc: Phỏng vấn/Briefing), nút xử lý 1 chạm ngay trên thẻ!
     - **Thẻ `Bảng tin & Hiếu hỉ nội bộ`**: Tin công ty + nhắc sự kiện sinh nhật/hiếu hỉ tháng.

3. **Multi-View Shift Timeline (`/admin/timeline`) — Điểm nhấn kỹ thuật UI**:
   - Bộ điều khiển đầu trang: Segmented Switcher **`Ngày` · `Tuần` · `Tháng` · `Năm`**, nút điều hướng `< Hôm nay >`, bộ lọc `Phòng ban / Chi nhánh / Loại ca`, nút **`+ Phân ca hàng loạt`**, và thanh chú giải màu ca (`HC`, `CA1`, `CA2`, `CA3 Đêm`, `Nghỉ phép`, `Công tác`, `OT`, `Lễ`).
   - **View Ngày (Day 24h Gantt)**: Trục giờ `00:00` → `23:00` (vạch chỉ giờ hiện tại *Now line* màu Indigo khi xem ngày hôm nay). Trên mỗi hàng nhân viên hiển thị 2 lớp thanh lồng gọn: lớp nền mờ là **Ca dự kiến** (`08:00–17:30`), lớp lõi sắc nét là **Giờ chấm công thực tế** (`07:58–17:42`) + thanh nối **OT** (`17:45–19:45`) nếu có! Bấm vào ô trống hoặc thanh ca mở Popover sửa ca/đăng ký OT ngay.
   - **View Tuần (Week 7-day Matrix)**: 7 cột T2–CN, mỗi ô là chip ca làm việc + giờ vào/ra tóm tắt, hỗ trợ copy ca từ tuần trước hoặc gán nhanh theo phòng ban.
   - **View Tháng (Month 31-day Matrix)**: Cột nhân viên sticky bên trái (`inset-inline-start: 0`), 28–31 cột ngày (tô nền nhạt cho T7/CN và ngày Lễ Tết), mỗi ô hiển thị mã ngắn (`HC`, `CA3`, `P`, `CT`, `L`, `X`) và tổng kết cuối hàng (`Công: 22.0 · OT: 8.5h`).
   - **View Năm (Year 12-month Capacity & Leave Timeline)**: Hỗ trợ **2 chế độ con**:
     - *Toàn công ty theo 12 tháng*: Bảng/Heatmap hiển thị từng nhân viên × 12 tháng (`T1..T12`), mỗi ô hiển thị tỷ lệ chuyên cần %, số ngày phép đã nghỉ, tổng giờ OT trong tháng (cảnh báo cam nếu tích lũy OT năm tiến sát `200h`). Click vào 1 ô tháng nhảy thẳng xuống **View Tháng** của đúng tháng đó!
     - *Lịch năm chi tiết của 1 nhân viên*: Lưới lịch **12 mini-calendar (Tháng 1 → Tháng 12)** cạnh nhau, tô màu từng ngày trong cả năm theo ca/nghỉ phép/công tác/lễ để HR nhìn trọn bức tranh 365 ngày chỉ trên 1 màn hình.

4. **Trạm Chấm công Đa phương thức (`/me/check-in`)**:
   - Giao diện chia 2 cột:
     - **Trái — Bảng điều khiển Check-in / Check-out trực tiếp**: Đồng hồ thời gian thực `tabular-nums`, hiển thị ca làm việc hôm nay, chọn/kích hoạt các lớp xác thực:
       - **Lớp 1 — GPS Geofence**: Gọi `navigator.geolocation.getCurrentPosition()`, tính khoảng cách tức thì trên UI + gửi server xác minh, hiển thị vòng radar khoảng cách (`Cách trụ sở 42m / Bán kính cho phép 150m` — xanh đạt / đỏ ngoài vùng) kèm chế độ giả lập/nhập tọa độ test khi thiết bị desktop không có GPS chip.
       - **Lớp 2 — Wi-Fi & IP văn phòng**: Hiển thị trạng thái kết nối mạng nhận diện từ server (`IP văn phòng hợp lệ` / nhập xác nhận SSID khi test nội bộ).
       - **Lớp 3 — Xác thực Khuôn mặt (WebRTC Camera)**: Khung camera bo tròn `16px` dùng `navigator.mediaDevices.getUserMedia` chụp snapshot gửi kèm khi chấm công, có hướng dẫn khung mặt & **graceful fallback** chọn/chụp ảnh tĩnh nếu trình duyệt không có webcam hoặc không cấp quyền.
       - Nút lớn **`Chấm công Vào ca`** / **`Chấm công Tan ca`** hiển thị phản hồi rõ ràng (`Đã ghi nhận lúc 08:01:24 · GPS + Khuôn mặt hợp lệ`).
     - **Phải — Nhật ký Quẹt thẻ & Chấm công trong ngày + Đơn Giải trình nhanh**: Danh sách các lần quẹt (từ App GPS/Face/WiFi hoặc từ Máy quẹt thẻ vật lý) và form gửi giải trình ngay tại chỗ nếu quên quẹt thẻ.

5. **Quy chuẩn Modern Web Guidance bắt buộc khi code Frontend**:
   - **Bảng dữ liệu (`responsive-table` + `sortable-table`)**: Mọi bảng dùng `<table>` có `<caption>`, `<th scope="col">`, nút `<button type="button">` bên trong `<th>` cho sắp xếp và đặt `aria-sort="ascending"|"descending"` trên `<th>` (không gán `aria-sort` lên button), bọc trong `.table-wrapper` có `role="region" tabindex="0" aria-labelledby="..."` và `container-type: inline-size` để thích ứng `@container` trên màn hình nhỏ (`320px–600px`).
   - **Modal & Drawer (`dialog` + `light-dismiss-a-dialog`)**: Mọi modal (Thêm nhân viên, Chi tiết hợp đồng, Phân ca, Duyệt đơn, Phiếu lương, Chấm công) phải dùng native **`<dialog>`** mở qua `.showModal()`, gắn `closedby="any"` (kèm fallback `pointerdown`/`pointerup` kiểm tra `getBoundingClientRect()` khi `!('closedBy' in HTMLDialogElement.prototype)` cho Safari), giữ `dialog:modal { overscroll-behavior: contain }` và `dialog::backdrop { overflow: hidden; overscroll-behavior: contain }` (không khóa `overflow: hidden` lên `body`), xóa `dialog.returnValue = ''` sau khi đóng, và không tự thêm `role="dialog"`/`aria-modal`.
   - **Tabs (`tabs`)**: Dùng `role="tablist"` / `role="tab"` / `role="tabpanel"` với `aria-selected`, chỉ báo tab active dùng pseudo-element `border-block-end` (không dùng màu sắc đơn lẻ theo WCAG 1.4.1), giữ tab trên 1 hàng (`overflow-x: auto`, `scrollIntoView({ block: 'nearest', inline: 'nearest' })`).
   - **Validation biểu mẫu (`validate-input-after-interaction`)**: Đặt gợi ý định dạng phía trên input, dùng `:user-invalid` / `:user-valid` (kèm fallback `WeakMap` chỉ khi `!CSS.supports('selector(:user-invalid)')`), đồng bộ `aria-invalid` và `aria-describedby` trỏ tới thông báo lỗi chỉ khi trường đang invalid.
   - **Ngày tháng không lệch múi giờ (`capture-location-agnostic-data`)**: Xử lý ngày sinh, ngày ký HĐ, ngày nghỉ phép, kỳ công, ca làm việc dạng chuỗi ISO thuần `YYYY-MM-DD` / `HH:mm` (hoặc `Temporal.PlainDate` / `PlainTime` kèm helper kiểm tra fallback an toàn), **tuyệt đối không** khởi tạo `new Date('2026-11-28')` rồi `.getDate()` gây trôi 1 ngày ở các múi giờ khác nhau!

---

## 4. DANH SÁCH FILE DỰ KIẾN & THỨ TỰ TRIỂN KHAI CHO CODEX

### Bước 1 — Tích hợp Ecosystem & Domain/Persistence (`BE/`)
1. Sửa `TenantDefaults.cs`, `ApplicationDbContext.cs`, `DatabaseInitializer.cs`, `TenantStore.Removal.cs`, `TenantRoutingMiddleware.cs`, `API/Program.cs`, `Gateway/appsettings.json`, `Gateway/Program.cs`.
2. Tạo 47 Entity trong `BE/src/Domain/Entities/Hrm/` + Enum/Constants trạng thái (`HrmStates.cs`).
3. Tạo Fluent Configurations trong `BE/src/Persistence/Configurations/Hrm/*.cs` (schema `"hrm"`).
4. Tạo `HrmFoundationSeed.cs` trong `BE/src/Persistence/Initialization/`.
5. Sinh EF Migration mới:
   ```powershell
   cd c:\Source\TemplateLandingPage\BE
   dotnet ef migrations add AddHrmModuleSchema --project src\Persistence --startup-project src\API
   dotnet ef migrations has-pending-model-changes --project src\Persistence --startup-project src\API
   ```

### Bước 2 — Calculators, CQRS Contracts, Handlers, Validators, Store & APIs (`BE/`)
1. Tạo `BE/src/Application/Abstractions/IHrmStore.cs` + `BE/src/Application/Services/Hrm/{HrmAttendanceCalculator,HrmPayrollCalculator,HrmInsuranceCalculator}.cs`.
2. Tạo Contracts `Command.cs`, `Query.cs`, `Response.cs` trong 10 thư mục con của `BE/src/Contract/Services/V1/Hrm/`.
3. Tạo Command/Query Handlers & FluentValidation Validators trong `BE/src/Application/UseCases/V1/{Commands,Queries}/Hrm/`.
4. Triển khai `BE/src/Persistence/Repositories/Hrm/HrmStore.*.cs` (chia partial theo nghiệp vụ: `Org.cs`, `Recruitment.cs`, `Appraisal.cs`, `Contracts.cs`, `Attendance.cs`, `LeaveOvertime.cs`, `TripsVehicles.cs`, `PayrollWelfare.cs`, `Insurance.cs`, `Dashboard.cs`) + đăng ký DI trong `Persistence/DependencyInjection/Extensions/ServiceCollectionExtensions.cs`.
5. Tạo Minimal APIs trong `BE/src/Presentation/APIs/Hrm/*.cs`.

### Bước 3 — Tests Backend (`BE/test/`)
1. `BE/test/Architecture.Tests/TenantArchitectureTests.cs`: Bổ sung test isolation cho module `Hrm`.
2. `BE/test/UnitTests/Application/Hrm/`:
   - `HrmPayrollCalculatorTests.cs`: Kiểm tra tính lương theo ngày công, OT ngày thường/cuối tuần/lễ/đêm, tách phần OT miễn thuế, giảm trừ gia cảnh `15.5M + 6.2M*N` & **biểu thuế 5 bậc 2026**, khấu trừ thử việc 10%.
   - `HrmInsuranceCalculatorTests.cs`: Kiểm tra tỷ lệ `10.5% / 21.5% / 2%`, trần BHXH/BHYT `50,600,000đ` (từ 07/2026), trần BHTN `20 × LTT vùng`, quy tắc 14 ngày không lương, **ốm đau nửa ngày (`0.5`)**, thai sản (6 tháng + trợ cấp 1 lần `5,060,000đ`), dưỡng sức `759,000đ/ngày`.
   - `HrmAttendanceCalculatorTests.cs`: Geofence GPS Haversine, đi muộn/về sớm với grace time, OT vượt trần 40h/tháng.
3. `BE/test/IntegrationTests/HrmFlowIntegrationTests.cs`:
   - Kiểm tra provisioning seed tự động khi cài app `hrm` trên tenant mới.
   - Kiểm tra cách ly multi-tenant (`tenantA` không thấy `tenantB`) và phân quyền (`User` gọi `/admin/*` nhận `403`, `User` không xem được phiếu lương của nhân viên khác).
   - Kiểm tra luồng end-to-end: Tuyển dụng `Apply -> Interview -> Hire -> LaborContract -> Addendum` -> Phân ca -> Chấm công GPS/Face -> Duyệt phép/OT/Công tác/Đặt xe đồng thời (409 khi trùng lịch xe) -> Chốt kỳ công -> Chạy Bảng lương -> Đối chiếu BHXH & Chế độ thai sản/ốm đau.

### Bước 4 — Tích hợp Portal/Tenant & Dựng trọn vẹn `FE_Hrm/` (Port `5181`)
1. Cập nhật `FE_Portal/src/applications.js`, `FE_Portal/.env.example`, `FE_Tenant/src/applications.js`, `scripts/verify-frontend-architecture.mjs`.
2. Tạo `FE_Hrm/` đầy đủ:
   - `src/styles/tokens.css` & `src/index.css` (Pagedone Evolved tokens + Light/Dark + `@media print`).
   - `src/api/` (`axios.js`, `hrmDashboardApi.js`, `hrmOrgApi.js`, `hrmRecruitmentApi.js`, `hrmAppraisalApi.js`, `hrmContractApi.js`, `hrmAttendanceApi.js`, `hrmLeaveOtApi.js`, `hrmTripVehicleApi.js`, `hrmPayrollWelfareApi.js`, `hrmInsuranceApi.js`, `hrmEssApi.js`).
   - `src/components/`: `SidebarRail.jsx`, `TopCommandBar.jsx`, `CommandPaletteModal.jsx`, `DataTable.jsx` (chuẩn `responsive-table` + `sortable-table`), `DialogModal.jsx` (chuẩn native `<dialog closedby="any">`), `AttendanceStackedChart.jsx`, `FaceCameraCapture.jsx`, `GpsRadarCheck.jsx`, `PayslipPrintDocument.jsx`, `WorkspaceGate.jsx`.
   - `src/components/timeline/`: `ShiftTimelineBoard.jsx` + `DayGanttView.jsx` + `WeekMatrixView.jsx` + `MonthMatrixView.jsx` + `YearHeatmapView.jsx` + `BatchAssignShiftModal.jsx`.
   - `src/pages/admin/`: Đủ 13 trang quản trị HRM.
   - `src/pages/me/` & `src/pages/careers/`: Đủ trang ESS nhân viên (`EssHomePage`, `SmartCheckInPage`, `EssSchedulePage`, `EssRequestsPage`, `EssPayslipsPage`) và `PublicCareersPage`.
3. Tạo Unit/Component Tests tại `FE_Hrm/test/` (test kiểm tra: `scopeRequest`/`assertCurrentScope`, chuyển 4 view Timeline Ngày/Tuần/Tháng/Năm, bảng sortable + modal light-dismiss, quy trình chấm công GPS/Face & tính thử lương/BHXH hiển thị đúng, phân quyền route `WorkspaceGate`).

---

## 5. LỆNH KIỂM CHỨNG SAU KHI CODEX HOÀN TẤT

```powershell
# 1. Kiểm tra Model & Migration Backend
cd c:\Source\TemplateLandingPage\BE
dotnet ef migrations has-pending-model-changes --project src\Persistence --startup-project src\API
dotnet build OnePortal.sln
dotnet test test\Architecture.Tests\OnePortal.Architecture.Tests.csproj
dotnet test test\UnitTests\OnePortal.UnitTests.csproj

# (Nếu có PostgreSQL test local chạy sẵn trên cổng 55432 / biến môi trường TEMPLATE_TEST_PG*)
dotnet test test\IntegrationTests\OnePortal.IntegrationTests.csproj --filter "FullyQualifiedName~HrmFlowIntegrationTests"

# 2. Kiểm tra kiến trúc ranh giới FE toàn monorepo
cd c:\Source\TemplateLandingPage
node scripts\verify-frontend-architecture.mjs

# 3. Cài đặt, test và build FE_Hrm, FE_Portal, FE_Tenant
cd c:\Source\TemplateLandingPage\FE_Hrm
npm ci
npm test
npm run build

cd c:\Source\TemplateLandingPage\FE_Portal
npm test
npm run build

cd c:\Source\TemplateLandingPage\FE_Tenant
npm test
npm run build
```
