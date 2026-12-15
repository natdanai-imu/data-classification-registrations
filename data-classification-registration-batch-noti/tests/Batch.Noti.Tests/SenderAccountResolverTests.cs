using batch.Config;
using batch.Services;
using Xunit;

namespace Batch.Noti.Tests;

public class SenderAccountResolverTests
{
    private static EmailSettings BuildSettings() => new()
    {
        Senders = new Dictionary<string, SmtpProfile>
        {
            ["Smtp"] = new()
            {
                Host = "smtp.gmail.com",
                Port = 465,
                Username = "a@gmail.com",
                Password = "p1",
                FromEmail = "a@gmail.com",
                FromName = "Account A",
                UseSsl = true
            },
            ["Smtp2"] = new()
            {
                Host = "smtp.gmail.com",
                Port = 465,
                Username = "b@gmail.com",
                Password = "p2",
                FromEmail = "b@gmail.com",
                FromName = "Account B",
                UseSsl = true
            }
        },
        DepartmentSenders = new Dictionary<string, string>
        {
            ["HRL3_PROCURE"] = "Smtp",
            ["TradeFinance"] = "Smtp2"
        }
    };

    [Fact]
    public void Resolve_MappedDepartment_ReturnsConfiguredSender()
    {
        var resolver = new SenderAccountResolver(BuildSettings());

        var hrl = resolver.Resolve("HRL3_PROCURE");
        Assert.NotNull(hrl);
        Assert.Equal("a@gmail.com", hrl!.Username);

        var tf = resolver.Resolve("TradeFinance");
        Assert.NotNull(tf);
        Assert.Equal("b@gmail.com", tf!.Username);
    }

    [Fact]
    public void Resolve_IsCaseInsensitive()
    {
        var resolver = new SenderAccountResolver(BuildSettings());

        var profile = resolver.Resolve("tRaDeFiNaNCE");

        Assert.NotNull(profile);
        Assert.Equal("b@gmail.com", profile!.Username);
    }

    [Fact]
    public void Resolve_UnknownDepartment_ReturnsNull()
    {
        var resolver = new SenderAccountResolver(BuildSettings());

        Assert.Null(resolver.Resolve("FINL2_TRE"));
        Assert.Null(resolver.Resolve("COLL2_RETAIL"));
    }

    [Fact]
    public void Resolve_MissingSenderKey_ReturnsNull()
    {
        var settings = BuildSettings();
        settings.DepartmentSenders["FINL2_TRE"] = "Smtp3";
        var resolver = new SenderAccountResolver(settings);

        Assert.Null(resolver.Resolve("FINL2_TRE"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_NullOrBlank_ReturnsNull(string? department)
    {
        var resolver = new SenderAccountResolver(BuildSettings());

        Assert.Null(resolver.Resolve(department));
    }

    [Fact]
    public void Resolve_NoDepartmentSenders_ReturnsNull()
    {
        var settings = BuildSettings();
        settings.DepartmentSenders.Clear();
        var resolver = new SenderAccountResolver(settings);

        Assert.Null(resolver.Resolve("HRL3_PROCURE"));
    }
}
