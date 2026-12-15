using batch.Config;
using Xunit;

namespace batch.Tests;

public class CronReschedulerLogicTests
{
    [Theory]
    [InlineData("0/30 * * * * ?", true)]
    [InlineData("0 5 * * * ?", true)]
    [InlineData("", false)]
    [InlineData("not-a-guarded", false)]
    public void IsValidCron_Validates(string? cron, bool expected)
        => Assert.Equal(expected, CronReschedulerLogic.IsValidCron(cron!));

    [Theory]
    // desired ต่างจากทั้ง scheduled และ lastApplied → ต้อง reschedule
    [InlineData("0 5 * * * ?", "0 10 * * * ?", "0/5 * * * * ?", true)]
    // desired เท่ากับ lastApplied → ไม่ reschedule ซ้ำ
    [InlineData("0/30 * * * * ?", "0/30 * * * * ?", "0/30 * * * * ?", false)]
    // desired เท่ากับ scheduled → Quartz ใช้อยู่แล้ว ไม่เข้าไปยุ่ง
    [InlineData("0/30 * * * * ?", "0/30 * * * * ?", "0 5 * * * ?", false)]
    // desired ว่าง/ส่งมาเป็น null → ไม่ reschedule
    [InlineData("0/30 * * * * ?", "", null, false)]
    public void NeedsReschedule_Decisions(
        string? scheduled,
        string? desired,
        string? lastApplied,
        bool expected)
        => Assert.Equal(
            expected,
            CronReschedulerLogic.NeedsReschedule(scheduled, desired, lastApplied));
}