import type { RolePermission } from "@/types/Permission";

const BASE = "/api/v1/permissions";

/** ดึง Authorization header จาก localStorage (สำหรับ AUTH2 mode) */
function getAuthHeaders(): Record<string, string> {
  if (typeof window === "undefined") return {};
  const token = localStorage.getItem("auth2_token");
  return token ? { Authorization: `Bearer ${token}` } : {};
}

/**
 * Backend returns:
 *   { success: true, data: { id, name, keys, ... } }
 * -> unwrap one level => payload
 */
function getPayload(json: unknown): RolePermission | null {
  type PermResponse = {
    success?: boolean;
    data?: { success?: boolean; data?: RolePermission } | RolePermission;
  };
  const j = json as PermResponse;
  if (!j?.success) return null; // backend-level failure
  // proxy route.ts ห่อเป็น { success, data } และ backend ก็ห่ออีกชั้น { success, data }
  // → unwrap 2 ระดับ: json.data.data
  const outer = j.data;
  const payload =
    (outer as { data?: RolePermission })?.data ?? (outer as RolePermission); // รองรับทั้ง nested และ flat
  if (!payload?.name) return null;
  return {
    id: payload.id,
    name: payload.name,
    keys: payload.keys ?? {},
  } as RolePermission;
}

/** GET /api/v1/permissions/{name} — ดึง Permission Profile ตามชื่อ */
export async function fetchRolePermission(
  name: string,
): Promise<RolePermission | null> {
  const res = await fetch(`${BASE}/${encodeURIComponent(name)}`, {
    headers: getAuthHeaders(),
  });
  const json = await res.json();
  return getPayload(json);
}
