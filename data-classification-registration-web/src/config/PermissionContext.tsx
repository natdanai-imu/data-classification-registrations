"use client";

import {
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import { useAuth2 } from "@/config/Auth2Context";
import { useAuthUserContext } from "@/config/AuthUserContext";
import { isAuth2Enabled, getAuthMode } from "@/config/authConfig";
import { fetchRolePermission } from "@/services/permission.service";
import type {
  PermissionAction,
  PermissionContextType,
  PermissionMap,
} from "@/types/Permission";
import { PERMISSION_ACTIONS } from "@/types/Permission";

// ─── Context 
const PermissionContext = createContext<PermissionContextType | null>(null);

// ─── Hook ────────────────────────────────────────────
export function usePermission(): PermissionContextType {
  const ctx = useContext(PermissionContext);
  if (!ctx) {
    throw new Error("usePermission must be used within <PermissionProvider>");
  }
  return ctx;
}

// ─── Props 
interface Props {
  children: ReactNode;
}

// Fallback: deny-by-default (100% Data-Driven)
// ไม่มี DENY_ALL fallback — role ที่ไม่มีใน DB หรือ API error → deny all
const DENY_ALL: PermissionMap = Object.freeze(
  Object.fromEntries(
    PERMISSION_ACTIONS.map((a) => [a as string, false]),
  ) as unknown as PermissionMap,
);

// Provider 
export function PermissionProvider({ children }: Props) {
  const [permissions, setPermissions] = useState<PermissionMap | null>(null);
  const [role, setRole] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  // อ่าน role จากทั้ง 2 Auth ระบบ
  const auth2 = useAuth2();
  const authAAA = useAuthUserContext();
  const authMode = getAuthMode();

  const currentRole = useMemo(() => {
    if (isAuth2Enabled()) return auth2.role ?? null;
    return authAAA.role ?? null;
  }, [authMode, auth2.role, authAAA.role]);

  //โหลด Permission
  const loadPermissions = useCallback(async (r: string) => {
    setLoading(true);
    try {
      const data = await fetchRolePermission(r);
      const map: PermissionMap = data?.keys ?? DENY_ALL;
      setPermissions(map);
      setRole(r);
    } catch {
      setPermissions(DENY_ALL);
      setRole(r);
    } finally {
      setLoading(false);
    }
  }, []);

  // Effect: โหลดเมื่อ role
  useEffect(() => {
    if (currentRole) {
      loadPermissions(currentRole);
    } else {
      setPermissions(null);
      setRole(null);
      setLoading(false);
    }
  }, [currentRole, loadPermissions]);

  // Auto-refresh: poll ทุก 15 วินาที + ล้าง cache ก่อนโหลด 
  useEffect(() => {
    if (!currentRole) return;

    const interval = setInterval(async () => {
      try {
        // ล้าง localStorage cache ที่เก่าออก (ถ้ามี)
        if (typeof window !== "undefined") {
          localStorage.removeItem(`perm_cache_${currentRole}`);
        }
        // เรียก backend ใหม่ทุกครั้ง (ไม่ให้ backend cache 5 นาทีบล็อก)
        await loadPermissions(currentRole);
      } catch (err) {
        console.warn("[Permission] Auto-refresh failed:", err);
      }
    }, 300_000);

    return () => clearInterval(interval);
  }, [currentRole, loadPermissions]);

  // can() — เช็คว่ามีสิทธิ์ไหม 
  const can = useCallback(
    (action: PermissionAction | string): boolean => {
      if (!permissions) return false;
      return permissions[action as PermissionAction] ?? false;
    },
    [permissions],
  );

  // refresh() — โหลดข้อมูลใหม่ทันที 
  const refresh = useCallback(async () => {
    if (currentRole) {
      await loadPermissions(currentRole);
    }
  }, [currentRole, loadPermissions]);

  // Context value 
  const value = useMemo<PermissionContextType>(
    () => ({ permissions, role, loading, can, refresh }),
    [permissions, role, loading, can, refresh],
  );

  return (
    <PermissionContext.Provider value={value}>
      {children}
    </PermissionContext.Provider>
  );
}
