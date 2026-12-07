using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Entities;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.UnitTests.Domain;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NormalizeEmail_TrimsAndUppercases()
    {
        Assert.Equal("JOHN@EXAMPLE.COM", User.NormalizeEmail("  John@Example.com "));
    }

    [Fact]
    public void NewUser_IsPendingVerification()
    {
        var user = new User();
        Assert.Equal(AccountStatus.PendingVerification, user.Status);
        Assert.False(user.IsEmailVerified);
    }

    [Fact]
    public void MarkEmailVerified_ActivatesAccount()
    {
        var user = new User();
        user.MarkEmailVerified(Now);
        Assert.True(user.IsEmailVerified);
        Assert.Equal(AccountStatus.Active, user.Status);
    }

    [Fact]
    public void Suspend_ThenReactivate_RestoresActiveWhenVerified()
    {
        var user = new User();
        user.MarkEmailVerified(Now);
        user.Suspend();
        Assert.Equal(AccountStatus.Suspended, user.Status);
        user.Reactivate();
        Assert.Equal(AccountStatus.Active, user.Status);
    }

    [Fact]
    public void Reactivate_WithoutVerifiedEmail_ReturnsToPendingVerification()
    {
        var user = new User();
        user.Suspend();
        user.Reactivate();
        Assert.Equal(AccountStatus.PendingVerification, user.Status);
    }

    [Fact]
    public void Reactivate_OnActiveAccount_Throws()
    {
        var user = new User();
        user.MarkEmailVerified(Now);
        Assert.Throws<DomainException>(() => user.Reactivate());
    }

    [Fact]
    public void Suspend_OnDeletedAccount_Throws()
    {
        var user = new User { Status = AccountStatus.Deleted };
        Assert.Throws<DomainException>(() => user.Suspend());
    }

    [Fact]
    public void FailedLogins_LockAccountAtThreshold_ThenSuccessResets()
    {
        var user = new User();
        user.RegisterFailedLogin(Now, 3, TimeSpan.FromMinutes(15));
        user.RegisterFailedLogin(Now, 3, TimeSpan.FromMinutes(15));
        Assert.False(user.IsLockedOut(Now));

        user.RegisterFailedLogin(Now, 3, TimeSpan.FromMinutes(15));
        Assert.True(user.IsLockedOut(Now));
        Assert.True(user.IsLockedOut(Now.AddMinutes(14)));
        Assert.False(user.IsLockedOut(Now.AddMinutes(16)));

        user.RegisterSuccessfulLogin(Now.AddMinutes(20));
        Assert.False(user.IsLockedOut(Now.AddMinutes(20)));
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Equal(Now.AddMinutes(20), user.LastLoginAtUtc);
    }
}
