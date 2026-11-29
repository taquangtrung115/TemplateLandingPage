namespace OnePortal.Persistence.Repositories.Hrm;

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<IReadOnlyList<JobView>>> ListJobsAsync(string? slug, bool @public, int? page, bool demoPreview, CancellationToken ct)
    {
        if (!CanAccess(@public ? Access.Public : Access.Admin)) return Denied<IReadOnlyList<JobView>>();
        var today = Today;
        var preview = @public && demoPreview;
        if (preview && !await database.Tenants.AsNoTracking().AnyAsync(row => row.Id == database.CurrentTenantId && row.Key == "personal", ct))
            return Missing<IReadOnlyList<JobView>>();
        var jobs = from row in database.HrmJobPostings.AsNoTracking()
                   join department in database.HrmDepartments.AsNoTracking() on row.DepartmentId equals department.Id
                   join branch in database.HrmBranches.AsNoTracking() on row.BranchId equals branch.Id
                   where (slug == null || row.Slug == slug) && (!@public || branch.IsActive && department.IsActive
                        && (preview ? row.IsDemo && row.Slug.StartsWith("demo-job-")
                            : !row.IsDemo && row.Status == "Published" && (row.Deadline == null || row.Deadline >= today)))
                   orderby row.Deadline, row.Id
                   select new JobView(row.Id, row.Slug, row.Title, row.Description, row.DepartmentId, department.Name,
                       row.BranchId, branch.Name, row.Deadline, row.Status, row.Revision);
        var rows = await jobs.Skip(Offset(page)).Take(Rows).ToListAsync(ct);
        return slug is not null && rows.Count == 0 ? Missing<IReadOnlyList<JobView>>() : Result.Success<IReadOnlyList<JobView>>(rows);
    }

    public async Task<Result<IReadOnlyList<CandidateView>>> ListCandidatesAsync(Guid? jobId, int? page, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<CandidateView>>();
        var query = from row in database.HrmCandidates.AsNoTracking()
                    join job in database.HrmJobPostings.AsNoTracking() on row.JobId equals job.Id
                    where !jobId.HasValue || jobId == row.JobId
                    orderby row.CreatedAtUtc descending, row.Id
                    select new CandidateView(row.Id, row.JobId, job.Title, row.FullName, row.Email, row.Phone, row.ResumeUrl, row.CoverLetter,
                        row.Stage, row.CreatedAtUtc, row.InterviewAtUtc, row.EmployeeId, row.Revision);
        return Result.Success<IReadOnlyList<CandidateView>>(await query.Skip(Offset(page)).Take(Rows).ToListAsync(ct));
    }
    #endregion

    #region Commands
    public Task<Result<Guid>> SaveJobAsync(Guid id, JobInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var slug = Clean(input.Slug).ToLowerInvariant();
        if (!Required(slug, 80) || !Regex.IsMatch(slug, "^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.NonBacktracking)
            || !Required(input.Title, 160) || !Required(input.Description, 4000) || input.Status is not ("Draft" or "Published" or "Paused" or "Closed")
            || input.Deadline is DateOnly deadline && (!ValidDate(deadline) || input.Status == "Published" && deadline < Today))
            return Invalid<Guid>("Kiểm tra đường dẫn, tiêu đề, mô tả, trạng thái và hạn nộp hồ sơ.");
        if (!await database.HrmDepartments.AsNoTracking().AnyAsync(row => row.Id == input.DepartmentId && row.IsActive
            && (row.BranchId == null || row.BranchId == input.BranchId), ct)
            || !await database.HrmBranches.AsNoTracking().AnyAsync(row => row.Id == input.BranchId && row.IsActive, ct))
            return Invalid<Guid>("Phòng ban hoặc chi nhánh không hợp lệ.");
        var row = id == Guid.Empty ? new HrmJobPosting() : await database.HrmJobPostings.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && (row.Revision != input.ExpectedRevision || row.IsDemo)) return Stale<Guid>();
        row.Slug = slug;
        row.Title = Clean(input.Title);
        row.Description = Clean(input.Description);
        row.DepartmentId = input.DepartmentId;
        row.BranchId = input.BranchId;
        row.Status = input.Status;
        row.Deadline = input.Deadline;
        if (id == Guid.Empty) database.HrmJobPostings.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> ApplyForJobAsync(CandidateInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.FullName, 160) || !Email(input.Email) || !Required(input.Phone, 40) || !Fits(input.CoverLetter, 4000)
            || !Fits(input.ResumeUrl, 1000) || !Required(input.Slug, 80)
            || (!string.IsNullOrWhiteSpace(input.ResumeUrl) && (!Uri.TryCreate(Clean(input.ResumeUrl), UriKind.Absolute, out var resume)
                || resume.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(resume.UserInfo))))
            return Invalid<Guid>("Nhập họ tên, email, số điện thoại và liên kết CV HTTPS hợp lệ.");
        var today = Today;
        var job = await database.HrmJobPostings.AsNoTracking().Where(row => row.Slug == input.Slug && !row.IsDemo && row.Status == "Published"
            && (row.Deadline == null || row.Deadline >= today) && database.HrmBranches.Any(branch => branch.Id == row.BranchId && branch.IsActive)
            && database.HrmDepartments.Any(department => department.Id == row.DepartmentId && department.IsActive))
            .Select(row => (Guid?)row.Id).SingleOrDefaultAsync(ct);
        if (!job.HasValue) return Missing<Guid>("Vị trí không còn nhận hồ sơ.");
        var email = Clean(input.Email).ToLowerInvariant();
        if (await database.HrmCandidates.AsNoTracking().AnyAsync(row => row.JobId == job && row.Email == email, ct))
            return Conflict<Guid>("Không thể nhận hồ sơ cho vị trí này. Nếu đã gửi, vui lòng kiểm tra lại thông tin.");
        var candidate = new HrmCandidate { JobId = job.Value, FullName = Clean(input.FullName), Email = email,
            Phone = Clean(input.Phone), ResumeUrl = Clean(input.ResumeUrl), CoverLetter = Clean(input.CoverLetter), CreatedAtUtc = Now };
        database.HrmCandidates.Add(candidate);
        return Result.Success(candidate.Id);
    }, ct, Access.Public);

    public Task<Result<bool>> SetCandidateStageAsync(Guid id, CandidateStageInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var row = await database.HrmCandidates.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        var next = row.Stage switch { "Applied" => "Screening", "Screening" => "Interview", "Interview" => "Offer", _ => null };
        if (row.Stage is "Hired" or "Rejected" || input.Stage != "Rejected" && input.Stage != next && !(row.Stage == "Interview" && input.Stage == "Interview"))
            return Conflict<bool>("Không thể chuyển giai đoạn này.");
        if (input.Stage is null || input.Stage == "Interview" && (input.InterviewAt is null || input.InterviewAt.Value.UtcDateTime <= Now))
            return Invalid<bool>("Chọn giai đoạn và thời gian phỏng vấn trong tương lai.");
        row.Stage = input.Stage;
        if (input.Stage == "Interview") row.InterviewAtUtc = input.InterviewAt!.Value.UtcDateTime;
        row.Revision++;
        return Result.Success(true);
    }, ct);

    public Task<Result<Guid>> HireCandidateAsync(Guid id, HireInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.EmployeeCode, 70) || !ValidDate(input.HireDate) || !Money(input.ProbationSalary) || input.ProbationSalary <= 0)
            return Invalid<Guid>("Nhập mã nhân viên, ngày bắt đầu và lương thử việc.");
        if (input.ProbationEndDate is not DateOnly endDate || !ValidDate(endDate) || endDate < input.HireDate)
            return Invalid<Guid>("Ngày kết thúc thử việc phải từ ngày bắt đầu trở đi.");
        var candidate = await database.HrmCandidates.SingleOrDefaultAsync(row => row.Id == id, ct);
        if (candidate is null) return Missing<Guid>();
        if (candidate.Revision != input.ExpectedRevision || candidate.Stage != "Offer") return Stale<Guid>();
        var job = await database.HrmJobPostings.AsNoTracking().Where(row => row.Id == candidate.JobId && !row.IsDemo)
            .Select(row => new { row.BranchId, row.DepartmentId }).SingleOrDefaultAsync(ct);
        if (job is null || !await ValidPlacementAsync(job.BranchId, job.DepartmentId, input.PositionId, ct))
            return Invalid<Guid>("Chức danh, phòng ban hoặc chi nhánh không hợp lệ.");
        var employee = new HrmEmployee { EmployeeCode = Clean(input.EmployeeCode).ToUpperInvariant(), FullName = candidate.FullName,
            WorkEmail = candidate.Email, PhoneNumber = candidate.Phone, DepartmentId = job.DepartmentId, BranchId = job.BranchId,
            PositionId = input.PositionId, HireDate = input.HireDate, Status = "Probation" };
        database.HrmEmployees.Add(employee);
        database.HrmLaborContracts.Add(new HrmLaborContract { EmployeeId = employee.Id, ContractType = "Probation",
            ContractNumber = $"TV-{employee.EmployeeCode}", SignedDate = input.HireDate, EffectiveFrom = input.HireDate, EffectiveTo = endDate,
            TaxMethod = "Flat10", BaseSalary = input.ProbationSalary, Status = "Draft" });
        candidate.EmployeeId = employee.Id;
        candidate.Stage = "Hired";
        candidate.Revision++;
        return Result.Success(employee.Id);
    }, ct);
    #endregion
}
