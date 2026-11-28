namespace OnePortal.Persistence.Repositories.Hrm;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<IReadOnlyList<CycleView>>> ListCyclesAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<CycleView>>();
        var rows = await database.HrmReviewCycles.AsNoTracking().OrderByDescending(row => row.StartDate)
            .ThenBy(row => row.Id).Take(100).ToListAsync(ct);
        return Result.Success<IReadOnlyList<CycleView>>(rows.Select(row => new CycleView(row.Id, row.Name, row.StartDate, row.EndDate,
            row.DueDate, row.Status, row.Revision, ReadCriteria(row.CriteriaJson))).ToArray());
    }

    public async Task<Result<IReadOnlyList<ReviewView>>> ListPerformanceReviewsAsync(Guid? cycleId, bool self, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<ReviewView>>();
        var employees = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking();
        var query = from row in database.HrmPerformanceReviews.AsNoTracking()
                    join employee in employees on row.EmployeeId equals employee.Id
                    join cycle in database.HrmReviewCycles.AsNoTracking() on row.CycleId equals cycle.Id
                    where !cycleId.HasValue || row.CycleId == cycleId
                    orderby employee.EmployeeCode, row.Id
                    select new { Review = row, employee.FullName, cycle.CriteriaJson };
        var rows = await query.Take(250).ToListAsync(ct);
        return Result.Success<IReadOnlyList<ReviewView>>(rows.Select(item =>
        {
            var row = item.Review;
            var canSeeFinal = !self || row.Status == "Finalized";
            return new ReviewView(row.Id, row.CycleId, row.EmployeeId, item.FullName, row.SelfScore, canSeeFinal ? row.ManagerScore : null,
                canSeeFinal ? row.Feedback : "", row.Status, row.Revision, ReadCriteria(item.CriteriaJson),
                JsonSerializer.Deserialize<AppraisalScore[]>(row.SelfBreakdownJson) ?? [],
                canSeeFinal ? JsonSerializer.Deserialize<AppraisalScore[]>(row.ManagerBreakdownJson) ?? [] : []);
        }).ToArray());
    }
    #endregion

    #region Commands
    public Task<Result<Guid>> SaveCycleAsync(Guid id, CycleInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Name, 160) || !ValidDate(input.StartDate) || !ValidDate(input.EndDate) || !ValidDate(input.DueDate)
            || input.EndDate < input.StartDate || input.DueDate < input.EndDate || input.Status is not ("Draft" or "Open" or "Closed"))
            return Invalid<Guid>("Kiểm tra tên kỳ, khoảng đánh giá, hạn nộp và trạng thái.");
        var row = id == Guid.Empty ? new HrmReviewCycle() : await database.HrmReviewCycles.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && (row.Revision != input.ExpectedRevision || row.Status == "Closed")) return Stale<Guid>();
        if (input.Criteria is not null)
        {
            if (!IsValidCriteria(input.Criteria)) return Invalid<Guid>("Tiêu chí phải có mã riêng, điểm tối đa hợp lệ và tổng trọng số bằng 100%.");
            var criteria = input.Criteria.Select(item => item with { Code = Clean(item.Code).ToUpperInvariant(), Title = Clean(item.Title) }).ToArray();
            if (!criteria.SequenceEqual(ReadCriteria(row.CriteriaJson)) && id != Guid.Empty &&
                await database.HrmPerformanceReviews.AsNoTracking().AnyAsync(review => review.CycleId == id, ct))
                return Conflict<Guid>("Kỳ đã có phiếu đánh giá. Tạo kỳ mới để đổi tiêu chí hoặc trọng số.");
            row.CriteriaJson = JsonSerializer.Serialize(criteria);
        }
        if (input.Status == "Closed" && await database.HrmPerformanceReviews.AsNoTracking()
            .AnyAsync(review => review.CycleId == id && review.Status != "Finalized", ct))
            return Conflict<Guid>("Còn phiếu đánh giá chưa hoàn tất.");
        row.Name = Clean(input.Name);
        row.StartDate = input.StartDate;
        row.EndDate = input.EndDate;
        row.DueDate = input.DueDate;
        row.Status = input.Status;
        if (id == Guid.Empty) database.HrmReviewCycles.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> SubmitSelfReviewAsync(Guid id, PerformanceInput input, CancellationToken ct) => SavePerformanceReviewAsync(id, input, true, ct);

    public Task<Result<Guid>> SavePerformanceReviewAsync(Guid id, PerformanceInput input, bool self, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Score is < 0 or > 100 || !Fits(input.Feedback, 1000))
            return Invalid<Guid>("Điểm đánh giá phải từ 0 đến 100.");
        var employeeId = self ? await SelfEmployeeIdAsync(ct) : null;
        if (self && !employeeId.HasValue) return Missing<Guid>();
        var row = id == Guid.Empty && !self ? new HrmPerformanceReview { CycleId = input.CycleId, EmployeeId = input.EmployeeId }
            : await database.HrmPerformanceReviews.SingleOrDefaultAsync(entry => entry.Id == id
                && (!self || entry.EmployeeId == employeeId), ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && (row.Revision != input.ExpectedRevision || row.Status == "Finalized")) return Stale<Guid>();
        var cycle = await database.HrmReviewCycles.AsNoTracking().Where(entry => entry.Id == row.CycleId && entry.Status == "Open")
            .Select(entry => new { entry.DueDate, entry.CriteriaJson }).SingleOrDefaultAsync(ct);
        if (cycle is null || self && cycle.DueDate < Today) return Conflict<Guid>("Kỳ đánh giá đã đóng hoặc quá hạn.");
        if (id == Guid.Empty && !await database.HrmEmployees.AsNoTracking().AnyAsync(entry => entry.Id == row.EmployeeId && !entry.IsDemo, ct))
            return Invalid<Guid>("Nhân viên không hợp lệ.");

        var criteria = ReadCriteria(cycle.CriteriaJson);
        var normalized = Array.Empty<AppraisalScore>();
        var score = criteria.Count == 0 ? input.Score : null;
        if (criteria.Count > 0 && input.Scores is { Count: > 0 })
        {
            if (!TryCalculateScore(criteria, input.Scores, out normalized, out var weighted))
                return Invalid<Guid>("Nhập đầy đủ điểm cho từng tiêu chí trong giới hạn cho phép.");
            score = weighted;
        }
        if ((self || input.Finalize) && score is null) return Invalid<Guid>("Cần có điểm trước khi nộp hoặc hoàn tất đánh giá.");
        if (self)
        {
            row.SelfScore = score;
            row.SelfBreakdownJson = JsonSerializer.Serialize(normalized);
            row.Status = "SelfSubmitted";
        }
        else
        {
            row.ManagerScore = score;
            row.ManagerBreakdownJson = JsonSerializer.Serialize(normalized);
            row.Feedback = Clean(input.Feedback);
            if (input.Finalize) row.Status = "Finalized";
        }
        if (id == Guid.Empty) database.HrmPerformanceReviews.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct, self ? Access.Employee : Access.Admin);
    #endregion

    #region Scorecard
    private static IReadOnlyList<AppraisalCriterion> ReadCriteria(string json) =>
        JsonSerializer.Deserialize<AppraisalCriterion[]>(json) ?? [];

    private static bool IsValidCriteria(IReadOnlyList<AppraisalCriterion> criteria) =>
        criteria.Count == 0 || criteria.Count <= 25 && criteria.All(item => item is not null && Required(item.Code, 24)
            && Clean(item.Code).All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
            && Required(item.Title, 160) && item.Weight is > 0 and <= 100 && item.MaxScore is > 0 and <= 100)
            && criteria.Select(item => Clean(item.Code)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == criteria.Count
            && criteria.Sum(item => item.Weight) == 100;

    private static bool TryCalculateScore(IReadOnlyList<AppraisalCriterion> criteria, IReadOnlyList<AppraisalScore> scores,
        out AppraisalScore[] normalized, out decimal weighted)
    {
        normalized = [];
        weighted = 0;
        if (scores.Count != criteria.Count) return false;
        var scoresByCode = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in scores)
        {
            if (item is null || !Required(item.Code, 24) || !scoresByCode.TryAdd(Clean(item.Code), item.Score)) return false;
        }
        var entries = new List<AppraisalScore>(criteria.Count);
        foreach (var item in criteria)
        {
            if (!scoresByCode.TryGetValue(item.Code, out var value) || value < 0 || value > item.MaxScore) return false;
            entries.Add(new AppraisalScore(item.Code, value));
            weighted += value / item.MaxScore * item.Weight;
        }
        normalized = entries.ToArray();
        weighted = Math.Round(weighted, 2, MidpointRounding.AwayFromZero);
        return true;
    }
    #endregion
}
