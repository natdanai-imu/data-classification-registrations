using batch.Config;
using Xunit;

namespace Batch.Noti.Tests;

public class CronReschedulerLogicTests
{
    [Theory]
    [InlineData("0 0 8 * * ?", "0 0 9 * * ?", null)]
    [InlineData("0 0 8 * * ?", "0 0 9 * * ?", "0 0 8 * * ?")]
    public void NeedsReschedule_CronChanged_ReturnsTrue(
        string scheduled,
        string desired,
        string? lastApplied)
    {
        Assert.True(CronReschedulerLogic.NeedsReschedule(scheduled, desired, lastApplied));
    }

    [Theory]
    [InlineData("0 0 8 * * ?", "0 0 8 * * ?", null)]
    [InlineData("0 0 8 * * ?", "0 0 8 * * ?", "0 0 8 * * ?")]
    public void NeedsReschedule_SameCron_ReturnsFalse(
        string scheduled,
        string desired,
        string? lastApplied)
    {
        Assert.False(CronReschedulerLogic.NeedsReschedule(scheduled, desired, lastApplied));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a cron")]
    [InlineData(null)]
    public void IsValidCron_Invalid_ReturnsFalse(string? cron)
    {
        Assert.False(CronReschedulerLogic.IsValidCron(cron));
    }

    [Fact]
    public void IsValidCron_ValidQuartzExpression_ReturnsTrue()
    {
        Assert.True(CronReschedulerLogic.IsValidCron("0 0 8 * * ?"));
    }
}