namespace api.Models
{
    // RegistrationStatus enum ถูกลบออกแล้ว
    // สถานะทั้งหมดถูกจัดการผ่าน workflow_status_configs collection ใน MongoDB
    // ดูที่ Services/RegistrationServices.cs -> _workflowTransitions Dictionary
}
