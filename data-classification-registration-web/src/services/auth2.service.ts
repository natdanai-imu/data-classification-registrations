"use client";

import type {
  IAuth2ChangePasswordRequest,
  IAuth2LoginRequest,
  IAuth2LoginResponse,
  IAuth2RefreshResponse,
  IAuth2ResetPasswordRequest,
} from "@/types/Auth2";

// localStorage Keys — แยกจากของเดิม (OIDC)
const A2_TOKEN = "auth2_token";
const A2_REFRESH = "auth2_refresh";
const A2_USER = "auth2_user";

// 1. Login — POST /api/auth2/login
export async function loginExternal(
  credentials: IAuth2LoginRequest,
): Promise<IAuth2LoginResponse> {
  const res = await fetch("/api/auth2/login", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(credentials),
  });

  const json = await res.json();

  // หน้าบ้านเรียกผ่าน Next.js proxy (relative /api/...) ซึ่งห่อ response เป็น
  // { success, data: { access_token, refresh_token, user } }
  // → อ่านจาก json.data (ไม่ใช่ json ตรง)
  if (!json?.success || !json?.data?.access_token) {
    throw json;
  }

  const data: IAuth2LoginResponse = json.data;

  // เก็บลง localStorage
  localStorage.setItem(A2_TOKEN, data.access_token);
  localStorage.setItem(A2_REFRESH, data.refresh_token);
  localStorage.setItem(A2_USER, JSON.stringify(data.user));

  return data;
}

// 2. Refresh Token — POST /api/auth2/refresh
export async function refreshExternalToken(): Promise<IAuth2RefreshResponse> {
  const refreshToken = localStorage.getItem(A2_REFRESH);
  if (!refreshToken) {
    throw new Error("No refresh token available");
  }

  const res = await fetch("/api/auth2/refresh", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ refresh_token: refreshToken }),
  });

  const json = await res.json();

  // ผ่าน Next.js proxy → ห่อเป็น { success, data: { access_token, ... } }
  if (!json?.success || !json?.data?.access_token) {
    throw json;
  }

  const data: IAuth2RefreshResponse = json.data;

  // อัปเดต token ใน localStorage
  localStorage.setItem(A2_TOKEN, data.access_token);
  if (data.refresh_token) {
    localStorage.setItem(A2_REFRESH, data.refresh_token);
  }

  return data;
}

// 3. Logout — POST /api/auth2/logout
export async function logoutExternal(): Promise<void> {
  const refreshToken = localStorage.getItem(A2_REFRESH);
  try {
    await fetch("/api/auth2/logout", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken }),
    });
  } catch {
    // ไม่ต้อง throw — logout ต้องสำเร็จแม้ network error
  }
  clearExternalStorage();
}

// 4. Clear storage — เฉพาะ keys ของ Auth2
export function clearExternalStorage(): void {
  localStorage.removeItem(A2_TOKEN);
  localStorage.removeItem(A2_REFRESH);
  localStorage.removeItem(A2_USER);
}

// 5. Forgot Password — POST /api/auth2/forgot-password
// รีเซ็ตรหัสผ่านโดยตรง (กรอก username + รหัสผ่านใหม่) ไม่ต้องใช้ token/อีเมล
export async function forgotPasswordExternal(
  username: string,
  newPassword: string,
): Promise<{ message: string }> {
  const res = await fetch("/api/auth2/forgot-password", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ username, newPassword }),
  });

  const json = await res.json();

  // Backend returns ApiResponse wrapper: { success, message, data }
  if (!json || json.success === false) {
    throw json;
  }

  const data = json.data ?? json;
  return { message: data.message ?? json.message ?? "เปลี่ยนรหัสผ่านเรียบร้อยแล้ว" };
}

// 6. Reset Password with Token — POST /api/auth2/reset-password
export async function resetPasswordExternal(
  token: string,
  newPassword: string,
): Promise<{ message: string }> {
  const body: IAuth2ResetPasswordRequest = { token, newPassword };
  const res = await fetch("/api/auth2/reset-password", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });

  const json = await res.json();
  if (!json || json.success === false) {
    throw json;
  }
  return json;
}

// 7. Change Password — POST /api/auth2/change-password
export async function changePasswordExternal(
  oldPassword: string,
  newPassword: string,
): Promise<{ message: string }> {
  const body: IAuth2ChangePasswordRequest = { oldPassword, newPassword };
  const res = await fetch("/api/auth2/change-password", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${getExternalToken()}`,
    },
    body: JSON.stringify(body),
  });

  const json = await res.json();
  if (!json || json.success === false) {
    throw json;
  }
  return json;
}

// 8. Helpers
export function getExternalToken(): string | null {
  if (typeof window === "undefined") return null;
  return localStorage.getItem(A2_TOKEN);
}

export function getExternalUserRaw(): string | null {
  return localStorage.getItem(A2_USER);
}

export function isExternalTokenExpired(token?: string): boolean {
  const t = token ?? getExternalToken();
  if (!t) return true;

  try {
    const payload = JSON.parse(atob(t.split(".")[1]));
    return payload.exp * 1000 < Date.now();
  } catch {
    return true;
  }
}
