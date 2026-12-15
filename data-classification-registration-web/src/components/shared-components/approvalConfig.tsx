import React from 'react';
import { RollbackOutlined, CloseCircleOutlined, CheckCircleOutlined } from '@ant-design/icons';

export interface UserAuthContext {
  role: string;
  can: (permission: string) => boolean;
}

export interface ApprovalButtonConfig {
  key: string;
  label: string;
  icon: React.ReactNode;
  permission?: string;
  roles?: string[];
  excludeRoles?: string[];
  style: React.CSSProperties;
  danger?: boolean;
}

const ALLOWED_ROLES_PER_STATUS: Record<string, string[]> = {
  ck01: ['Checker', 'Admin'],
  bu01: ['BUHead', 'Admin'],
};

const EXCLUDE_STATUSES = ['ma01', 'ma02', 'ma03', 'ds01', 'ds02', 'ds03', 'ds04'];

export const nextStatusMapping: Record<string, Record<string, string>> = {
  ck01: {
    rollback: 'ma02',
    reject: 'ck02',
    approve: 'bu01',
  },
  bu01: {
    rollback: 'ma03',
    reject: 'bu03',
    approve: 'bu02',
  },
};

export const approvalButtons: ApprovalButtonConfig[] = [
  {
    key: 'rollback',
    label: 'ตีกลับ',
    icon: <RollbackOutlined />,
    permission: 'approveRejectReturn',
    roles: ['Checker', 'BUHead', 'Admin'],
    excludeRoles: ['Maker', 'Auditor'],
    style: { color: '#722ED1', borderColor: '#722ED1', backgroundColor: '#F9F0FF', height: 42, borderRadius: 6, fontWeight: 500 },
  },
  {
    key: 'reject',
    label: 'ไม่อนุมัติ',
    icon: <CloseCircleOutlined />,
    permission: 'approveRejectReturn',
    roles: ['Checker', 'BUHead', 'Admin'],
    excludeRoles: ['Maker', 'Auditor'],
    danger: true,
    style: { backgroundColor: '#E02424', color: '#fff', height: 42, borderRadius: 6, fontWeight: 500 },
  },
  {
    key: 'approve',
    label: 'อนุมัติข้อมูล',
    icon: <CheckCircleOutlined />,
    permission: 'approveRejectReturn',
    roles: ['Checker', 'BUHead', 'Admin'],
    excludeRoles: ['Maker', 'Auditor'],
    style: { backgroundColor: '#0E9F6E', color: '#fff', border: 'none', height: 42, borderRadius: 6, fontWeight: 500 },
  },
];

export const shouldShowApprovalActions = (status: string, role?: string | null): boolean => {
  const currentStatus = String(status || '').toLowerCase();
  const currentRole = String(role || '').trim().toLowerCase();

  console.group('[DEBUG] shouldShowApprovalActions');
  console.log('Status Input:', status, '=> (Normalized):', currentStatus);
  console.log('Role Input:', role, '=> (Normalized):', currentRole);

  if (EXCLUDE_STATUSES.includes(currentStatus)) {
    console.warn(`Status "${currentStatus}" อยู่ใน EXCLUDE_STATUSES`);
    console.groupEnd();
    return false;
  }

if (ALLOWED_ROLES_PER_STATUS[currentStatus]) {
    const allowedRoles = ALLOWED_ROLES_PER_STATUS[currentStatus].map((r) => r.toLowerCase());
    const isAllowed = allowedRoles.includes(currentRole);

    console.log(`Allowed Roles สำหรับ status "${currentStatus}":`, allowedRoles);
    console.log(`ผลการเช็ค Role "${currentRole}":`, isAllowed ? 'มีสิทธิ์' : 'ไม่มีสิทธิ์');
    console.groupEnd();

    return isAllowed;
  }

  console.warn(`ไม่พบการตั้งค่าสำหรับ status "${currentStatus}" ใน ALLOWED_ROLES_PER_STATUS`);
  console.groupEnd();
  return false;
};

export const getVisibleApprovalButtons = (
  status: string,
  user: UserAuthContext
): ApprovalButtonConfig[] => {
  console.group('[DEBUG] getVisibleApprovalButtons');

  const canShowActions = shouldShowApprovalActions(status, user.role);
  if (!canShowActions) {
    console.warn('shouldShowApprovalActions เป็น false -> คืนค่าปุ่มเป็น []');
    console.groupEnd();
    return [];
  }

  const userRole = String(user.role || '').trim().toLowerCase();

  const filteredButtons = approvalButtons.filter((btn) => {
    console.group(` ตรวจสอบปุ่ม: "${btn.key}" (${btn.label})`);

    if (btn.excludeRoles && btn.excludeRoles.map((r) => r.toLowerCase()).includes(userRole)) {
      console.warn(`ติด Exclude Role: ${userRole}`);
      console.groupEnd();
      return false;
    }

    if (btn.roles && btn.roles.length > 0 && !btn.roles.map((r) => r.toLowerCase()).includes(userRole)) {
      console.warn(`Role "${userRole}" ไม่อยู่ในรายการที่อนุญาต:`, btn.roles);
      console.groupEnd();
      return false;
    }

    if (btn.permission && btn.permission !== 'all') {
      const hasPermission = user.can(btn.permission);
      console.log(`ตรวจสอบ Permission "${btn.permission}":`, hasPermission ? 'ผ่าน' : 'ไม่ผ่าน');
      
      if (!hasPermission) {
        console.groupEnd();
        return false;
      }
    }

    console.log(`"${btn.key}" ผ่านการตรวจสอบการแสดงผล`);
    console.groupEnd();
    return true;
  });

  console.log('ปุ่มที่ผ่านการกรองทั้งหมด:', filteredButtons.map((b) => b.key));
  console.groupEnd();

  return filteredButtons;
};