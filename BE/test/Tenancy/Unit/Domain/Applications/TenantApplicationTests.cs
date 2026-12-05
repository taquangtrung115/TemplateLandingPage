namespace OnePortal.Tests.Tenancy.Unit.Domain.Applications;

using OnePortal.Domain.Entities.Tenancy;
using Xunit;

public sealed class TenantApplicationTests
{
    [Fact]
    public void QuotingSelfRegistrationIsClosedByDefaultAndCanBeConfigured()
    {
        var application = TenantApplication.Create(Guid.NewGuid(), "quoting");
        Assert.False(application.AllowSelfRegistration);

        application.Configure(true, true);
        Assert.True(application.AllowSelfRegistration);

        application.Configure(true, false);
        Assert.False(application.AllowSelfRegistration);
    }
}
