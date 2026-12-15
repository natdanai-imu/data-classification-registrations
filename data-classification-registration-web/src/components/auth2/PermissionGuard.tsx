"use client";

import type { ReactNode } from "react";
import { usePermission } from "@/config/PermissionContext";
import type { PermissionAction } from "@/types/Permission";
import { Result } from "antd";

/**
 * PermissionGuard — ควบคุมการแสดงผล UI ตาม permission
 *
 * 3 MODE:
 *   1. <PermissionGuard action="dataEntry">     — show/hide ตาม permission
 *   2. <PermissionGuard action="dataEntry" mode="disabled"> — แสดงแต่ disabled
 *   3. <PermissionGuard action="dataEntry" mode="fallback" fallback={<p>No access</p>}>
 *
 * ตัวอย่าง:
 *   <PermissionGuard action="canRegisterUser">
 *     <Button>สร้างผู้ใช้ใหม่</Button>
 *   </PermissionGuard>
 *
 *   <PermissionGuard action="dataEntry" mode="disabled">
 *     <Input placeholder="กรอกข้อมูล" />
 *   </PermissionGuard>
 */
interface Props {
  children: ReactNode;
  /** ชื่อ permission action (ดูจาก PERMISSION_ACTIONS) */
  action: PermissionAction;
  /**
   * hidden   = ไม่ render children ถ้าไม่มีสิทธิ์ (default)
   * disabled = render แต่เพิ่ม props disabled (ใช้กับ antd component)
   * fallback = render fallback แทน children
   */
  mode?: "hidden" | "disabled" | "fallback";
  /** fallback content ที่จะแสดง ถ้าใช้ mode="fallback" */
  fallback?: ReactNode;
  /** แสดง full-page 403 ถ้าไม่มีสิทธิ์ */
  showForbidden?: boolean;
}

export default function PermissionGuard({
  children,
  action,
  mode = "hidden",
  fallback,
  showForbidden = false,
}: Props) {
  const { can, loading } = usePermission();
  const allowed = can(action);

  if (loading) return null; // กำลังโหลด permission

  if (allowed) return <>{children}</>;

  // ไม่มีสิทธิ์
  switch (mode) {
    case "disabled":
      // ใช้ React.cloneElement เพื่อเพิ่ม disabled prop
      // คาดหวังว่า children เป็น React element ตัวเดียว
      if (isAntdComponent(children)) {
        return <DisabledWrapper>{children}</DisabledWrapper>;
      }
      return <div style={{ opacity: 0.5, pointerEvents: "none", cursor: "not-allowed" }}>{children}</div>;

    case "fallback":
      return <>{fallback ?? null}</>;

    case "hidden":
    default:
      if (showForbidden) {
        return (
          <Result
            status="403"
            title="403"
            subTitle="คุณไม่มีสิทธิ์เข้าถึงส่วนนี้"
          />
        );
      }
      return null;
  }
}

/** ตรวจสอบว่า children เป็น antd component ที่รองรับ disabled prop */
function isAntdComponent(child: ReactNode): boolean {
  if (typeof child !== "object" || child === null || !("type" in child)) return false;
  // Ant Design components ที่รับ disabled prop
  const supported = ["Button", "Input", "Select", "Switch", "Checkbox", "Radio", "DatePicker", "InputNumber", "Tag"];
  const compType = (child as React.ReactElement).type;
  const compName =
    typeof compType === "string"
      ? compType
      : (compType as any)?.displayName ?? (compType as any)?.name ?? "";
  return supported.some((n) => compName.includes(n));
}

/** Wrapper ที่ inject disabled prop ให้ antd component */
function DisabledWrapper({ children }: { children: ReactNode }) {
  if (!children || typeof children !== "object" || !("type" in children)) {
    return <>{children}</>;
  }
  const child = children as React.ReactElement<{ disabled?: boolean }>;
  return <>{child.type ? <child.type {...child.props} disabled /> : children}</>;
}
