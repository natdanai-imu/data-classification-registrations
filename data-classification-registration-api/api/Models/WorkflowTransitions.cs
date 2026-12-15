using System;
using System.Collections.Generic;

namespace api.Models
{
    public static class WorkflowTransitions
    {
        private static readonly Dictionary<string, List<string>> AllowedTransitions = new(StringComparer.OrdinalIgnoreCase)
        {
            // Maker สามารถยื่นส่งตรวจสอบใหม่ได้จากสถานะเหล่านี้
            { "MA01", new() { "CK01" } },
            { "MA02", new() { "CK01" } },
            { "MA03", new() { "CK01" } },
            { "CK03", new() { "CK01" } }, 

            // Checker สามารถอนุมัติ (BU), ปฏิเสธ (CK), ส่งกลับแก้ไข (MA หรือ CK)
            { "CK01", new() { "BU01", "CK02", "MA02", "CK03" } },

            // BU Head สามารถอนุมัติเข้าคลัง (BU), ปฏิเสธ (BU), ส่งกลับแก้ไข (MA)
            { "BU01", new() { "BU02", "BU03", "MA03" } },

            // Destruction Transitions: Maker ส่งทำลาย (DS) จาก DS หรือสถานะตีกลับ (DS, DS)
            { "DS05", new() { "DS01" } },
            { "DS03", new() { "DS01", "DS05" } },
            { "DS04", new() { "DS01", "DS05" } },
            { "DS01", new() { "DS02", "DS03", "REJECTED" } },
            { "DS02", new() { "DESTROYED", "DS04", "REJECTED" } }
        };

        public static bool IsValidTransition(string currentStatus, string targetStatus)
        {
            if (string.IsNullOrEmpty(currentStatus) || string.IsNullOrEmpty(targetStatus)) return false;
            return AllowedTransitions.TryGetValue(currentStatus.Trim(), out var allowed) 
                   && allowed.Contains(targetStatus.Trim(), StringComparer.OrdinalIgnoreCase);
        }
    }
}
