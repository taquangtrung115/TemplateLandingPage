namespace OnePortal.Contract.Services.V1.Hrm.Insurance;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListRulesQuery() : IQuery<IReadOnlyList<StatutoryRuleView>>;
public sealed record ListInsuranceDeclarationsQuery(int? Year, int? Page) : IQuery<IReadOnlyList<InsuranceDeclarationView>>;
public sealed record ListInsuranceContributionsQuery(Guid PeriodId, int? Page) : IQuery<IReadOnlyList<InsuranceContributionView>>;
public sealed record ListInsuranceProfilesQuery(bool Self, int? Page) : IQuery<IReadOnlyList<InsuranceProfileView>>;
