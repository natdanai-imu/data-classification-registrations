import { env } from "next-runtime-env";

export type AuthMode = "AAA" | "AUTH2" | "AUTO";

export function getAuthMode(): AuthMode {
  const mode = (env("NEXT_PUBLIC_AUTH_MODE") || "").toUpperCase();
  if (mode === "AUTH2" || mode === "AUTO") return mode as AuthMode;
  return "AAA";
}

/** ตรวจสอบว่าเป็น AUTH2 หรือ AUTO ที่ต้องใช้ Auth2 flow */
export function isAuth2Enabled(): boolean {
  const mode = getAuthMode();
  return mode === "AUTH2" || mode === "AUTO";
}

/** ได้ path ของหน้า login ตาม Auth Mode ที่เลือก */
export function getLoginPath(): string {
  return isAuth2Enabled() ? "/auth2/login" : "/auth/login";
}

/** ได้ list ของ path ที่เกี่ยวข้องกับ auth (สำหรับ bypass guard) */
export function getAuthPaths(): string[] {
  return isAuth2Enabled()
    ? ["/auth2", "/health"]
    : ["/auth", "/health"];
}
