using batch.Config;
using Microsoft.Extensions.Options;

namespace batch.Services;

public class ExpireCalculator
{
    private readonly ErrorMessagesOptions _errors;

    public ExpireCalculator(IOptions<BatchSettings> batchSettings)
    {
        _errors = batchSettings.Value.ErrorMessages;
    }

    public DateTime Calculate(
        DateTime documentDate,
        int retentionPeriodHardCopy,
        int retentionPeriodElectronic,
        int? destructionPeriodHardMonths,
        int? destructionPeriodElecMonths)
    {
        if (documentDate == default)
        {
            throw new ArgumentException(_errors.DocumentDateRequired);
        }

        // แปลงเป็น local time สำหรับการคำนวณ
        var localDocDate = documentDate.Kind == DateTimeKind.Utc 
            ? documentDate.ToLocalTime() 
            : documentDate;

        // คำนวณแยกตามประเภทเอกสาร
        DateTime? expireHard = null;
        DateTime? expireElec = null;

        // คำนวณสำหรับ Hard Copy
        if (retentionPeriodHardCopy > 0 && destructionPeriodHardMonths.HasValue && destructionPeriodHardMonths > 0)
        {
            var expireDate = localDocDate.AddMonths(retentionPeriodHardCopy);
            var snapToFirstDay = new DateTime(expireDate.Year, expireDate.Month, 1, 0, 0, 0, DateTimeKind.Local);
            expireHard = snapToFirstDay.AddMonths(destructionPeriodHardMonths.Value);
        }

        // คำนวณสำหรับ Electronic
        if (retentionPeriodElectronic > 0 && destructionPeriodElecMonths.HasValue && destructionPeriodElecMonths > 0)
        {
            var expireDate = localDocDate.AddMonths(retentionPeriodElectronic);
            var snapToFirstDay = new DateTime(expireDate.Year, expireDate.Month, 1, 0, 0, 0, DateTimeKind.Local);
            expireElec = snapToFirstDay.AddMonths(destructionPeriodElecMonths.Value);
        }

        // เลือกวันที่มากที่สุด (ถ้ามีทั้งสองประเภท)
        DateTime result;
        if (expireHard.HasValue && expireElec.HasValue)
        {
            result = expireHard > expireElec ? expireHard.Value : expireElec.Value;
        }
        else if (expireHard.HasValue)
        {
            result = expireHard.Value;
        }
        else if (expireElec.HasValue)
        {
            result = expireElec.Value;
        }
        else
        {
            throw new ArgumentException(_errors.RetentionMustBePositive);
        }

        // แปลงกลับเป็น UTC
        return result.Kind == DateTimeKind.Local ? result.ToUniversalTime() : result;
    }
}