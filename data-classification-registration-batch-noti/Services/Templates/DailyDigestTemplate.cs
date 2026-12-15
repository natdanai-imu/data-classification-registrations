using System.Globalization;
using System.Text;
using batch.Models;
using batch.Config;
using Microsoft.Extensions.Options;

namespace batch.Services.Templates;

public class DailyDigestTemplate
{
    private static readonly CultureInfo ThaiCulture = CultureInfo.GetCultureInfo("th-TH");
    private readonly MessagesOptions _m;

    public DailyDigestTemplate(IOptions<MessagesOptions> messages)
    {
        _m = messages.Value;
    }

    private static string FormatDate(DateTime date) =>
        date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public string BuildSubject(NotificationGroup group)
    {
        var overdue = group.Items.Count(x => x.OffsetDays > 0);
        var today = group.Items.Count(x => x.OffsetDays == 0);
        var upcoming = group.Items.Count(x => x.OffsetDays < 0);

        var dept = string.IsNullOrWhiteSpace(group.Department)
            ? _m.DigestSubjectDefault
            : _m.DigestSubjectDept.Replace("{Dept}", group.Department);

        if (!string.IsNullOrWhiteSpace(group.MakerName))
        {
            dept = $"{dept} (คุณ {group.MakerName})";
        }

        return dept
            .Replace("{Count}", group.Items.Count.ToString())
            .Replace("{Overdue}", overdue.ToString())
            .Replace("{Today}", today.ToString())
            .Replace("{Upcoming}", upcoming.ToString());
    }

    public string BuildHtmlBody(NotificationGroup group, DateTime now)
    {
        var sb = new StringBuilder();

        sb.AppendLine("""
            <!DOCTYPE html>
            <html>
            <head><meta charset="UTF-8"></head>
            <body style="font-family:'Segoe UI',sans-serif;max-width:640px;margin:0 auto;">
            """);


        var deptLabel = string.IsNullOrWhiteSpace(group.Department)
            ? _m.DigestHeaderDefault
            : _m.DigestHeaderDept.Replace("{Dept}", EscapeHtml(group.Department));

        if (!string.IsNullOrWhiteSpace(group.MakerName))
        {
            deptLabel += $" (ผู้จัดทำ: {EscapeHtml(group.MakerName)})";
        }

        sb.AppendLine($"""
            <div style="background:#37474f;color:white;padding:20px;border-radius:6px 6px 0 0;">
              <h1 style="margin:0;font-size:22px;">📋 DCR — {deptLabel}</h1>
              <p style="margin:4px 0 0;opacity:.8;">{FormatDate(now)} — {_m.DigestActionRequired.Replace("{Count}", group.Items.Count.ToString())}</p>
            </div>
            """);


        var overdue = group.Items.Where(x => x.OffsetDays > 0).OrderByDescending(x => x.OffsetDays).ToList();
        var today = group.Items.Where(x => x.OffsetDays == 0).ToList();
        var upcoming = group.Items.Where(x => x.OffsetDays < 0).OrderBy(x => x.OffsetDays).ToList();

        sb.AppendLine("""
            <table style="width:100%;margin:0;border-collapse:collapse;">
            <tr>
            """);

        if (overdue.Count > 0)
            sb.AppendLine($"""
                <td style="width:33%;padding:12px;text-align:center;background:#ffebee;border-bottom:3px solid #c62828;">
                  <div style="font-size:28px;color:#c62828;font-weight:bold;">{overdue.Count}</div>
                  <div style="font-size:12px;color:#c62828;">{_m.DigestOverdueCard}</div>
                </td>
                """);

        if (today.Count > 0)
            sb.AppendLine($"""
                <td style="width:33%;padding:12px;text-align:center;background:#fff3e0;border-bottom:3px solid #e65100;">
                  <div style="font-size:28px;color:#e65100;font-weight:bold;">{today.Count}</div>
                  <div style="font-size:12px;color:#e65100;">{_m.DigestTodayCard}</div>
                </td>
                """);

        if (upcoming.Count > 0)
            sb.AppendLine($"""
                <td style="width:33%;padding:12px;text-align:center;background:#e3f2fd;border-bottom:3px solid #1565c0;">
                  <div style="font-size:28px;color:#1565c0;font-weight:bold;">{upcoming.Count}</div>
                  <div style="font-size:12px;color:#1565c0;">{_m.DigestUpcomingCard}</div>
                </td>
                """);

        sb.AppendLine("</tr></table>");


        if (overdue.Count > 0)
        {
            sb.AppendLine($"""
                <h2 style="color:#c62828;margin:16px 0 8px;">{_m.DigestOverdueTitle}</h2>
                <table style="width:100%;border-collapse:collapse;">
                <thead><tr style="background:#ffcdd2;">
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColNo}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColDocument}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColDepartment}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColOwner}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColNotiDate}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColExpireDate}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColOverdueDays}</th>
                </tr></thead><tbody>
                """);
            AppendRows(sb, overdue, "#c62828", now);
            sb.AppendLine("</tbody></table>");
        }


        if (today.Count > 0)
        {
            sb.AppendLine($"""
                <h2 style="color:#e65100;margin:16px 0 8px;">{_m.DigestTodayTitle}</h2>
                <table style="width:100%;border-collapse:collapse;">
                <thead><tr style="background:#ffe0b2;">
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColNo}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColDocument}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColDepartment}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColOwner}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColNotiDate}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColExpireDate}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColStatus}</th>
                </tr></thead><tbody>
                """);
            AppendRowsToday(sb, today);
            sb.AppendLine("</tbody></table>");
        }


        if (upcoming.Count > 0)
        {
            sb.AppendLine($"""
                <h2 style="color:#1565c0;margin:16px 0 8px;">{_m.DigestUpcomingTitle}</h2>
                <table style="width:100%;border-collapse:collapse;">
                <thead><tr style="background:#bbdefb;">
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColNo}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColDocument}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:left;">{_m.DigestColDepartment}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColOwner}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColNotiDate}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColExpireDate}</th>
                  <th style="padding:6px;border:1px solid #ddd;text-align:center;">{_m.DigestColRemainingDays}</th>
                </tr></thead><tbody>
                """);
            AppendRows(sb, upcoming, "#1565c0", now);
            sb.AppendLine("</tbody></table>");
        }


        sb.AppendLine($"""
            <div style="font-size:11px;color:#888;margin-top:20px;padding:12px;border-top:1px solid #ddd;text-align:center;">
              <p style="margin:2px 0;">{_m.DigestFooterAuto}</p>
              <p style="margin:2px 0;">{_m.DigestFooterIgnore}</p>
            </div>
            </body></html>
            """);

        return sb.ToString();
    }

    public string BuildTextBody(NotificationGroup group, DateTime now)
    {
        var sb = new StringBuilder();

        var deptLabel = string.IsNullOrWhiteSpace(group.Department)
            ? _m.DigestHeaderDefault
            : _m.DigestHeaderDept.Replace("{Dept}", group.Department);

        if (!string.IsNullOrWhiteSpace(group.MakerName))
        {
            deptLabel += $" (ผู้จัดทำ: {group.MakerName})";
        }

        var overdue = group.Items.Where(x => x.OffsetDays > 0).OrderByDescending(x => x.OffsetDays).ToList();
        var today = group.Items.Where(x => x.OffsetDays == 0).ToList();
        var upcoming = group.Items.Where(x => x.OffsetDays < 0).OrderBy(x => x.OffsetDays).ToList();

        sb.AppendLine($"DCR — {deptLabel}");
        sb.AppendLine($"{FormatDate(now)} | {_m.DigestActionRequired.Replace("{Count}", group.Items.Count.ToString())}");
        sb.AppendLine();

        if (overdue.Count > 0)
        {
            sb.AppendLine($"{_m.DigestOverdueTitle} ({_m.DigestCountFormat.Replace("{Count}", overdue.Count.ToString())})");
            AppendTextRows(sb, overdue, _m.DigestTextOverdueLabel, now);
            sb.AppendLine();
        }

        if (today.Count > 0)
        {
            sb.AppendLine($"{_m.DigestTodayTitle} ({_m.DigestCountFormat.Replace("{Count}", today.Count.ToString())})");
            AppendTextRows(sb, today, _m.DigestTextTodayLabel, now);
            sb.AppendLine();
        }

        if (upcoming.Count > 0)
        {
            sb.AppendLine($"{_m.DigestUpcomingTitle} ({_m.DigestCountFormat.Replace("{Count}", upcoming.Count.ToString())})");
            AppendTextRows(sb, upcoming, _m.DigestTextRemainingLabel, now);
            sb.AppendLine();
        }

        sb.AppendLine(_m.DigestFooterAuto);
        sb.AppendLine(_m.DigestFooterIgnore);

        return sb.ToString();
    }

    private static int GetDisplayDays(NotificationGroupItem item, DateTime now)
    {
        if (item.ExpireDate.Date > now.Date)
        {
            var diff = (item.ExpireDate.Date - now.Date).Days;
            return diff > 0 ? diff : Math.Abs(item.OffsetDays);
        }
        if (item.ExpireDate.Date < now.Date)
        {
            var diff = (now.Date - item.ExpireDate.Date).Days;
            return diff > 0 ? diff : Math.Abs(item.OffsetDays);
        }
        return Math.Abs(item.OffsetDays);
    }

    private void AppendTextRows(StringBuilder sb, List<NotificationGroupItem> items, string dayLabel, DateTime now)
    {
        sb.AppendLine(_m.DigestTextRowsHeader.Replace("{DayLabel}", dayLabel));

        foreach (var item in items)
        {
            var displayDays = GetDisplayDays(item, now);
            sb.AppendLine(
                $"{item.DocumentName} | {item.Department} | {item.MakerName ?? item.MakerCode} | " +
                $"{FormatDate(item.NotificationDate)} | " +
                $"{FormatDate(item.ExpireDate)} | " +
                $"{displayDays}");
        }
    }

    private void AppendRows(StringBuilder sb, List<NotificationGroupItem> items, string color, DateTime now)
    {
        var i = 1;
        foreach (var item in items)
        {
            var displayDays = GetDisplayDays(item, now);
            sb.AppendLine($"""
                <tr>
                  <td style="padding:6px;border:1px solid #ddd;">{i++}</td>
                  <td style="padding:6px;border:1px solid #ddd;">{EscapeHtml(item.DocumentName)}</td>
                  <td style="padding:6px;border:1px solid #ddd;">{EscapeHtml(item.Department)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;">{EscapeHtml(item.MakerName ?? item.MakerCode)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;white-space:nowrap;">{FormatDate(item.NotificationDate)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;white-space:nowrap;">{FormatDate(item.ExpireDate)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;color:{color};font-weight:bold;">{displayDays}</td>
                </tr>
                """);
        }
    }

    private void AppendRowsToday(StringBuilder sb, List<NotificationGroupItem> items)
    {
        var i = 1;
        foreach (var item in items)
        {
            sb.AppendLine($"""
                <tr>
                  <td style="padding:6px;border:1px solid #ddd;">{i++}</td>
                  <td style="padding:6px;border:1px solid #ddd;">{EscapeHtml(item.DocumentName)}</td>
                  <td style="padding:6px;border:1px solid #ddd;">{EscapeHtml(item.Department)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;">{EscapeHtml(item.MakerName ?? item.MakerCode)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;white-space:nowrap;">{FormatDate(item.NotificationDate)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;white-space:nowrap;">{FormatDate(item.ExpireDate)}</td>
                  <td style="padding:6px;border:1px solid #ddd;text-align:center;color:#e65100;font-weight:bold;">{_m.DigestTodayBadge}</td>
                </tr>
                """);
        }
    }

    private static string EscapeHtml(string? text) =>
        (text ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
