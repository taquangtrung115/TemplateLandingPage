namespace OnePortal.Persistence.Repositories.Hrm;

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;
using OnePortal.Domain.Entities.Hrm;
using OnePortal.Persistence.Repositories.Tenancy;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<OrganizationView>> GetOrganizationAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<OrganizationView>();
        var branches = await database.HrmBranches.AsNoTracking().OrderBy(row => row.Code)
            .Select(row => new BranchView(row.Id, row.Code, row.Name, row.IsActive, row.Revision, row.Address,
                row.InsuranceRegion, row.Latitude, row.Longitude, row.GeofenceRadiusMeters)).Take(500).ToListAsync(ct);
        var departments = await database.HrmDepartments.AsNoTracking().OrderBy(row => row.Code)
            .Select(row => new DepartmentView(row.Id, row.Code, row.Name, row.IsActive, row.Revision, row.BranchId, row.ParentDepartmentId))
            .Take(500).ToListAsync(ct);
        var positions = await database.HrmPositions.AsNoTracking().OrderBy(row => row.Code)
            .Select(row => new PositionView(row.Id, row.Code, row.Name, row.IsActive, row.Revision, row.DepartmentId))
            .Take(500).ToListAsync(ct);
        var members = await (from role in database.ApplicationRoles("hrm", database.CurrentTenantId)
                             join user in database.Users.AsNoTracking() on role.UserId equals user.Id
                             where role.IsActive && user.IsActive
                             orderby user.Email, user.Id
                             select new MemberView(user.Id, user.Email, database.HrmEmployees
                                 .Where(employee => employee.UserId == user.Id).Select(employee => (Guid?)employee.Id).FirstOrDefault()))
            .Take(500).ToListAsync(ct);
        return Result.Success(new OrganizationView(branches, departments, positions, members));
    }

    public async Task<Result<IReadOnlyList<EmployeeView>>> ListEmployeesAsync(string? search, int? page, int? pageSize, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<EmployeeView>>();
        if (!Fits(search, 120)) return Invalid<IReadOnlyList<EmployeeView>>("Từ khóa quá dài.");
        var query = database.HrmEmployees.AsNoTracking();
        if (Required(search, 120))
        {
            var value = "%" + Clean(search).Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(row => EF.Functions.ILike(row.FullName, value, "\\")
                || EF.Functions.ILike(row.EmployeeCode, value, "\\") || EF.Functions.ILike(row.WorkEmail, value, "\\"));
        }

        var size = Math.Clamp(pageSize ?? Rows, 1, 100);
        return Result.Success<IReadOnlyList<EmployeeView>>(await query.OrderBy(row => row.EmployeeCode).ThenBy(row => row.Id)
            .Skip(Offset(page, size)).Take(size).Select(EmployeeProjection).ToListAsync(ct));
    }

    public async Task<Result<EmployeeView>> GetEmployeeAsync(Guid id, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<EmployeeView>();
        var row = await database.HrmEmployees.AsNoTracking().Where(row => row.Id == id).Select(EmployeeProjection).SingleOrDefaultAsync(ct);
        return row is null ? Missing<EmployeeView>() : Result.Success(row);
    }

    public async Task<Result<IReadOnlyList<DependentView>>> ListDependentsAsync(Guid id, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<DependentView>>();
        return Result.Success<IReadOnlyList<DependentView>>(await database.HrmEmployeeDependents.AsNoTracking()
            .Where(row => row.EmployeeId == id).OrderBy(row => row.EffectiveFrom).ThenBy(row => row.Id).Take(100)
            .Select(row => new DependentView(row.Id, row.FullName, row.Relationship, row.EffectiveFrom, row.EffectiveTo, row.IsApprovedForTax)).ToListAsync(ct));
    }

    private static readonly Expression<Func<HrmEmployee, EmployeeView>> EmployeeProjection = row => new(
        row.Id, row.UserId, row.EmployeeCode, row.FullName, row.WorkEmail, row.PhoneNumber, row.DateOfBirth,
        row.BranchId, row.DepartmentId, row.PositionId, row.ManagerId, row.Status, row.HireDate, row.IsDemo, row.Revision);
    #endregion

    #region Commands
    public Task<Result<Guid>> SaveBranchAsync(Guid id, BranchInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Code, 80) || !Required(input.Name, 160) || !Fits(input.Address, 160)
            || input.InsuranceRegion is < 1 or > 4 || input.GeofenceRadiusMeters is < 25 or > 2000
            || input.Latitude.HasValue != input.Longitude.HasValue
            || (input.Latitude is double latitude && input.Longitude is double longitude && !Coordinates(latitude, longitude)))
            return Invalid<Guid>("Kiểm tra mã, tên, vùng bảo hiểm, tọa độ và bán kính từ 25 đến 2.000 m.");

        var row = id == Guid.Empty ? new HrmBranch() : await database.HrmBranches.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        row.Code = Clean(input.Code).ToUpperInvariant();
        row.Name = Clean(input.Name);
        row.Address = Clean(input.Address);
        row.InsuranceRegion = input.InsuranceRegion;
        row.Latitude = input.Latitude;
        row.Longitude = input.Longitude;
        row.GeofenceRadiusMeters = input.GeofenceRadiusMeters;
        row.IsActive = input.IsActive;
        if (id == Guid.Empty) database.HrmBranches.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> SaveDepartmentAsync(Guid id, DepartmentInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Code, 80) || !Required(input.Name, 160)) return Invalid<Guid>("Nhập mã và tên phòng ban.");
        if (input.BranchId.HasValue && !await database.HrmBranches.AsNoTracking().AnyAsync(row => row.Id == input.BranchId && row.IsActive, ct))
            return Invalid<Guid>("Chi nhánh không hoạt động.");
        if (input.ParentDepartmentId.HasValue)
        {
            var parents = await database.HrmDepartments.AsNoTracking().Select(row => new { row.Id, row.ParentDepartmentId, row.IsActive })
                .ToDictionaryAsync(row => row.Id, ct);
            var seen = new HashSet<Guid> { id };
            for (var parent = input.ParentDepartmentId; parent.HasValue;)
            {
                if (!seen.Add(parent.Value) || !parents.TryGetValue(parent.Value, out var entry) || !entry.IsActive)
                    return Invalid<Guid>("Phòng ban cấp trên không hợp lệ.");
                parent = entry.ParentDepartmentId;
            }
        }

        var row = id == Guid.Empty ? new HrmDepartment() : await database.HrmDepartments.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        row.Code = Clean(input.Code).ToUpperInvariant();
        row.Name = Clean(input.Name);
        row.BranchId = input.BranchId;
        row.ParentDepartmentId = input.ParentDepartmentId;
        row.IsActive = input.IsActive;
        if (id == Guid.Empty) database.HrmDepartments.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> SavePositionAsync(Guid id, PositionInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Code, 80) || !Required(input.Name, 160)) return Invalid<Guid>("Nhập mã và chức danh.");
        if (input.DepartmentId.HasValue && !await database.HrmDepartments.AsNoTracking().AnyAsync(row => row.Id == input.DepartmentId && row.IsActive, ct))
            return Invalid<Guid>("Phòng ban không hoạt động.");
        var row = id == Guid.Empty ? new HrmPosition() : await database.HrmPositions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        row.Code = Clean(input.Code).ToUpperInvariant();
        row.Name = Clean(input.Name);
        row.DepartmentId = input.DepartmentId;
        row.IsActive = input.IsActive;
        if (id == Guid.Empty) database.HrmPositions.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> SaveEmployeeAsync(Guid id, EmployeeInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.EmployeeCode, 80) || !Required(input.FullName, 160) || !Email(input.WorkEmail) || !Fits(input.PhoneNumber, 40)
            || !ValidDate(input.HireDate) || input.DateOfBirth is DateOnly birth && (!ValidDate(birth) || birth >= input.HireDate)
            || input.Status is not ("Active" or "Onboarding" or "Probation" or "OnLeave" or "Terminated"))
            return Invalid<Guid>("Kiểm tra mã nhân viên, họ tên, email, trạng thái và ngày vào làm.");

        var row = id == Guid.Empty ? new HrmEmployee() : await database.HrmEmployees.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        if (row.IsDemo) return Conflict<Guid>("Hồ sơ minh họa chỉ dùng để xem.");
        if (!await ValidPlacementAsync(input.BranchId, input.DepartmentId, input.PositionId, ct))
            return Invalid<Guid>("Chi nhánh, phòng ban và chức danh phải đang hoạt động và phù hợp.");
        if (input.UserId.HasValue && row.UserId != input.UserId)
        {
            if (!await database.ApplicationRoles("hrm", database.CurrentTenantId)
                .AnyAsync(member => member.UserId == input.UserId && member.IsActive && database.Users.Any(account => account.Id == member.UserId && account.IsActive), ct))
                return Invalid<Guid>("Tài khoản chưa có quyền truy cập HRM trong workspace.");
            if (await database.HrmEmployees.AsNoTracking().AnyAsync(employee => employee.UserId == input.UserId, ct))
                return Conflict<Guid>("Tài khoản đã được liên kết với một hồ sơ nhân sự khác.");
        }
        if (input.ManagerId.HasValue && (input.ManagerId == row.Id || !await database.HrmEmployees.AsNoTracking()
            .AnyAsync(x => x.Id == input.ManagerId && x.Status != "Terminated" && !x.IsDemo, ct)))
            return Invalid<Guid>("Quản lý trực tiếp không hợp lệ.");

        row.UserId = input.UserId;
        row.EmployeeCode = Clean(input.EmployeeCode).ToUpperInvariant();
        row.FullName = Clean(input.FullName);
        row.WorkEmail = Clean(input.WorkEmail).ToLowerInvariant();
        row.PhoneNumber = Clean(input.PhoneNumber);
        row.DateOfBirth = input.DateOfBirth;
        row.BranchId = input.BranchId;
        row.DepartmentId = input.DepartmentId;
        row.PositionId = input.PositionId;
        row.ManagerId = input.ManagerId;
        row.Status = input.Status;
        row.HireDate = input.HireDate;
        if (id == Guid.Empty) database.HrmEmployees.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> CreateDependentAsync(Guid id, DependentInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.FullName, 160) || input.Relationship is not ("Child" or "Spouse" or "Parent" or "Other")
            || !ValidDate(input.EffectiveFrom) || input.EffectiveTo is DateOnly end && (!ValidDate(end) || end < input.EffectiveFrom))
            return Invalid<Guid>("Kiểm tra họ tên, quan hệ và thời gian giảm trừ.");
        if (!await database.HrmEmployees.AsNoTracking().AnyAsync(row => row.Id == id && !row.IsDemo, ct)) return Missing<Guid>();
        var dependent = new HrmEmployeeDependent { EmployeeId = id, FullName = Clean(input.FullName), Relationship = input.Relationship,
            EffectiveFrom = input.EffectiveFrom, EffectiveTo = input.EffectiveTo, IsApprovedForTax = input.IsApprovedForTax };
        database.HrmEmployeeDependents.Add(dependent);
        return Result.Success(dependent.Id);
    }, ct);

    private Task<bool> ValidPlacementAsync(Guid branchId, Guid departmentId, Guid positionId, CancellationToken ct) =>
        (from branch in database.HrmBranches.AsNoTracking()
         from department in database.HrmDepartments.AsNoTracking()
         from position in database.HrmPositions.AsNoTracking()
         where branch.Id == branchId && branch.IsActive && department.Id == departmentId && department.IsActive
            && (department.BranchId == null || department.BranchId == branch.Id)
            && position.Id == positionId && position.IsActive && (position.DepartmentId == null || position.DepartmentId == department.Id)
         select position.Id).AnyAsync(ct);
    #endregion
}
