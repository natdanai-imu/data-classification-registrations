/** PBAC permission action keys — ตรงกับ backend /api/v1/permissions */
export const PERMISSION_ACTIONS = [
  "dataEntry",            // บันทึกข้อมูล
  "editDeleteData",       // แก้ไข/ลบข้อมูล
  "viewAssetTxAndExport", // ดูข้อมูล + Export
  "approveRejectReturn",  // อนุมัติ/ปฏิเสธ/ส่งคืน
  "bulkImport",           // นำเข้าแบบ Bulk
  "viewExportGraph",      // ดู Graph
  "viewExportReport",     // ดู Report
  "auditLog",             // ดู Audit Log
  "canRegisterUser",      // สร้างผู้ใช้ใหม่
] as const;

export type PermissionAction = (typeof PERMISSION_ACTIONS)[number];

/** Permissions map — key = action, value = true/false */
export type PermissionMap = {
  [K in PermissionAction]: boolean;
};

/** RolePermission — ข้อมูลจาก API /api/v1/permissions/{name}
 *  หลัง proxy unwrap แล้วจะได้ { id, name, keys, ... }
 *  PermissionContext จัดการ map name → role, keys → permissions
 */
export interface RolePermission {
  id: string;
  /** ชื่อ profile (Admin, Maker, …) — frontend ใช้เป็น role */
  name: string;
  /** Dictionary of 8 permission keys */
  keys: PermissionMap;
}

/** Context type */
export interface PermissionContextType {
  /** Permission map ของ role ปัจจุบัน */
  permissions: PermissionMap | null;
  /** role ปัจจุบัน */
  role: string | null;
  /** กำลังโหลด? */
  loading: boolean;
  /** ตรวจสอบว่า role มีสิทธิ์ทำ action นี้ไหม */
  can: (action: PermissionAction | string) => boolean;
  /** รีเฟรช permission จาก API ใหม่ */
  refresh: () => Promise<void>;
}
