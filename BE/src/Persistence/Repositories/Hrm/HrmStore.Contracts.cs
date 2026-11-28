namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Contracts;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<IReadOnlyList<LaborContractView>>> ListContractsAsync(int? expiringDays, Guid? employeeId, int? page, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<LaborContractView>>();
        var today = Today;
        var threshold = today.AddDays(Math.Clamp(expiringDays ?? 30, 1, 365));
        var contracts = from row in database.HrmLaborContracts.AsNoTracking()
                        join employee in database.HrmEmployees.AsNoTracking() on row.EmployeeId equals employee.Id
                        where !employeeId.HasValue || row.EmployeeId == employeeId
                        where !expiringDays.HasValue || row.Status == "Active" && row.EffectiveTo >= today && row.EffectiveTo <= threshold
                        orderby row.EffectiveTo, row.ContractNumber, row.Id
                        select new LaborContractView(row.Id, row.EmployeeId, employee.FullName, row.ContractNumber, row.ContractType, row.SignedDate,
                            row.EffectiveFrom, row.EffectiveTo, row.BaseSalary, row.InsuranceSalary, row.TaxMethod, row.Status, row.Note, row.Revision);
        return Result.Success<IReadOnlyList<LaborContractView>>(await contracts.Skip(Offset(page)).Take(Rows).ToListAsync(ct));
    }

    public async Task<Result<IReadOnlyList<AddendumView>>> ListAddendumsAsync(Guid id, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<AddendumView>>();
        return Result.Success<IReadOnlyList<AddendumView>>(await database.HrmContractAddendums.AsNoTracking().Where(row => row.ContractId == id)
            .OrderByDescending(row => row.EffectiveFrom).ThenBy(row => row.Id).Take(100)
            .Select(row => new AddendumView(row.Id, row.AddendumNumber, row.EffectiveFrom, row.BaseSalary, row.InsuranceSalary, row.Summary, row.Revision)).ToListAsync(ct));
    }
    #endregion

    #region Commands
    public Task<Result<Guid>> SaveContractAsync(Guid id, ContractInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.ContractNumber, 80) || input.ContractType is not ("Probation" or "FixedTerm" or "Indefinite" or "Service")
            || input.TaxMethod is not ("Progressive" or "Flat10" or "NonResident")
            || input.Status is not ("Draft" or "Active" or "Terminated") || !ValidDate(input.SignedDate) || !ValidDate(input.EffectiveFrom)
            || input.EffectiveTo is DateOnly end && (!ValidDate(end) || end < input.EffectiveFrom)
            || input.ContractType is "Probation" or "FixedTerm" && input.EffectiveTo is null
            || input.ContractType == "Indefinite" && input.EffectiveTo.HasValue
            || !Money(input.BaseSalary) || !Money(input.InsuranceSalary) || !Fits(input.Note, 1000))
            return Invalid<Guid>("Kiểm tra thông tin hợp đồng, kỳ hiệu lực và số tiền.");
        if (!await database.HrmEmployees.AsNoTracking().AnyAsync(row => row.Id == input.EmployeeId && !row.IsDemo, ct))
            return Invalid<Guid>("Nhân viên không hợp lệ.");

        var row = id == Guid.Empty ? new HrmLaborContract() : await database.HrmLaborContracts.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && (row.Revision != input.ExpectedRevision || row.EmployeeId != input.EmployeeId)) return Stale<Guid>();
        if (id != Guid.Empty && row.Status != "Draft")
            return Conflict<Guid>("Hợp đồng đã có hiệu lực. Hãy dùng phụ lục để cập nhật mức lương.");
        if (input.Status == "Active" && await database.HrmLaborContracts.AsNoTracking().AnyAsync(x => x.Id != id
            && x.EmployeeId == input.EmployeeId && x.Status == "Active"
            && (x.EffectiveTo == null || x.EffectiveTo >= input.EffectiveFrom)
            && (input.EffectiveTo == null || x.EffectiveFrom <= input.EffectiveTo), ct))
            return Conflict<Guid>("Nhân viên đã có hợp đồng hiệu lực trong thời gian này.");

        row.EmployeeId = input.EmployeeId;
        row.ContractNumber = Clean(input.ContractNumber).ToUpperInvariant();
        row.ContractType = input.ContractType;
        row.SignedDate = input.SignedDate;
        row.EffectiveFrom = input.EffectiveFrom;
        row.EffectiveTo = input.EffectiveTo;
        row.BaseSalary = input.BaseSalary;
        row.InsuranceSalary = input.InsuranceSalary;
        row.TaxMethod = input.TaxMethod;
        row.Status = input.Status;
        row.Note = Clean(input.Note);
        if (id == Guid.Empty) database.HrmLaborContracts.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> CreateAddendumAsync(Guid id, AddendumInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.AddendumNumber, 80) || !ValidDate(input.EffectiveFrom) || !Money(input.BaseSalary)
            || !Money(input.InsuranceSalary) || !Required(input.Summary, 1000))
            return Invalid<Guid>("Kiểm tra mã phụ lục, nội dung, ngày hiệu lực và mức lương.");
        var contract = await database.HrmLaborContracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.Status == "Active", ct);
        if (contract is null) return Missing<Guid>();
        if (input.EffectiveFrom < contract.EffectiveFrom || (contract.EffectiveTo.HasValue && input.EffectiveFrom > contract.EffectiveTo))
            return Invalid<Guid>("Ngày hiệu lực phải nằm trong thời hạn hợp đồng.");
        var row = new HrmContractAddendum { ContractId = id, AddendumNumber = Clean(input.AddendumNumber).ToUpperInvariant(),
            EffectiveFrom = input.EffectiveFrom, BaseSalary = input.BaseSalary, InsuranceSalary = input.InsuranceSalary, Summary = Clean(input.Summary) };
        database.HrmContractAddendums.Add(row);
        return Result.Success(row.Id);
    }, ct);
    #endregion
}
