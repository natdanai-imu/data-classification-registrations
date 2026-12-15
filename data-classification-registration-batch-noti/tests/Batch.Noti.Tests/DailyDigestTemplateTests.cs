using batch.Models;
using batch.Config;
using batch.Services.Templates;
using Microsoft.Extensions.Options;
using Xunit;

namespace Batch.Noti.Tests;

public class DailyDigestTemplateTests
{
    private static readonly MessagesOptions DefaultMessages = new();

    private static DailyDigestTemplate BuildTemplate() =>
        new(Options.Create(DefaultMessages));

    private static NotificationGroup BuildGroup() => new()
    {
        Department = "ITL2_INFRA",
        RecipientEmails = ["it@test.com"],
        Items =
        [
            new NotificationGroupItem
            {
                DocumentName = "สัญญา <ฉบับที่ 1> & ภาคผนวก",
                Department = "ITL2_INFRA",
                ExpireDate = new DateTime(2026, 7, 20),
                NotificationDate = new DateTime(2026, 7, 5),
                OffsetDays = -15,
                MakerName = "Maker A",
                MakerCode = "M-001"
            },
            new NotificationGroupItem
            {
                DocumentName = "บันทึกข้อตกลง",
                Department = "ITL2_INFRA",
                ExpireDate = new DateTime(2026, 8, 5),
                NotificationDate = new DateTime(2026, 8, 5),
                OffsetDays = 0,
                MakerName = "Maker B",
                MakerCode = "M-002"
            },
            new NotificationGroupItem
            {
                DocumentName = "สัญญาเช่า",
                Department = "ITL2_INFRA",
                ExpireDate = new DateTime(2026, 8, 20),
                NotificationDate = new DateTime(2026, 8, 5),
                OffsetDays = 15,
                MakerName = "Maker C",
                MakerCode = "M-003"
            }
        ]
    };

    private static readonly DateTime Now = new(2026, 8, 5, 9, 0, 0);

    [Fact]
    public void BuildSubject_ContainsCountsByType()
    {
        var template = BuildTemplate();

        var subject = template.BuildSubject(BuildGroup());

        Assert.Contains("ITL2_INFRA", subject);
        Assert.Contains("3 รายการ", subject);
        Assert.Contains("เลยกำหนด 1", subject);
        Assert.Contains("วันนี้ 1", subject);
        Assert.Contains("เตือน 1", subject);
    }

    [Fact]
    public void BuildSubject_NoDepartment_UsesDefaultLabel()
    {
        var group = BuildGroup();
        group.Department = "";
        var template = BuildTemplate();

        var subject = template.BuildSubject(group);

        Assert.Contains("สรุปรายวัน", subject);
    }

    [Fact]
    public void BuildHtmlBody_EscapesHtmlInDocumentNames()
    {
        var template = BuildTemplate();

        var html = template.BuildHtmlBody(BuildGroup(), Now);

        Assert.Contains("&lt;ฉบับที่ 1&gt;", html);
        Assert.Contains("&amp;", html);
        Assert.DoesNotContain("<ฉบับที่ 1>", html);
    }

    [Fact]
    public void BuildHtmlBody_ContainsAllThreeSections()
    {
        var template = BuildTemplate();

        var html = template.BuildHtmlBody(BuildGroup(), Now);

        Assert.Contains("🚨 เลยกำหนด", html);
        Assert.Contains("⏰ ครบกำหนดวันนี้", html);
        Assert.Contains("🔔 กำลังจะหมดอายุ", html);
        Assert.Contains("ITL2_INFRA", html);
    }

    [Fact]
    public void BuildHtmlBody_UsesProvidedDate_FormattedAsDdMmYyyy()
    {
        var template = BuildTemplate();

        var html = template.BuildHtmlBody(BuildGroup(), new DateTime(2026, 8, 5));

        Assert.Contains("05/08/2026", html);
    }

    [Fact]
    public void BuildTextBody_ContainsRowsHeaderAndFooter()
    {
        var template = BuildTemplate();

        var text = template.BuildTextBody(BuildGroup(), Now);

        Assert.Contains("สัญญา", text);
        Assert.Contains("ITL2_INFRA", text);
        Assert.Contains("เกิน (วัน)", text);
        Assert.Contains("ไม่ต้องตอบกลับ", text);
        Assert.Contains("3 รายการ", text);
    }

    [Fact]
    public void BuildTextBody_EmptyGroup_StillHasHeaderAndFooter()
    {
        var template = BuildTemplate();
        var group = new NotificationGroup { Department = "", Items = [] };

        var text = template.BuildTextBody(group, Now);

        Assert.Contains("สรุปการแจ้งเตือนประจำวัน", text);
        Assert.Contains("0 รายการ", text);
    }
}
