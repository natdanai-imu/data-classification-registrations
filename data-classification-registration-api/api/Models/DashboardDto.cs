using System.Collections.Generic;

namespace api.Models
{
    public class DashboardResponseDto
    {
        public MakerDashboardStats? Maker { get; set; }
        public ApproverDashboardStats? Checker { get; set; }
        public ApproverDashboardStats? BuHead { get; set; }
    }

    public class MakerDashboardStats
    {
        public long TotalItems { get; set; }
        public long ReturnedItems { get; set; }
        public long ApprovedItems { get; set; }
        public long DestructionDueThisMonth { get; set; }

        public ProgressStats Classification { get; set; } = new ProgressStats();
        public ProgressStats Destruction { get; set; } = new ProgressStats();
    }

    public class ApproverDashboardStats
    {
        public long PendingApproval { get; set; }
        public long ReturnedItems { get; set; }
        public long ApprovedItems { get; set; }
        public long RejectedItems { get; set; }

        public ProgressStats Classification { get; set; } = new ProgressStats();
        public ProgressStats Destruction { get; set; } = new ProgressStats();
    }

    public class ProgressStats
    {
        public int CompletedPercent { get; set; }
        public int InProgressPercent { get; set; }
        public int NotStartedPercent { get; set; }
    }

    public class DashboardObject
    {
        public string Status { get; set; } = string.Empty;
        public long Count { get; set; }
    }
}