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
import {
  loginExternal as apiLogin,
  logoutExternal as apiLogout,
  clearExternalStorage,
  getExternalToken,
  getExternalUserRaw,
  isExternalTokenExpired,
  refreshExternalToken,
} from "@/services/auth2.service";
import type {
  IAuth2ContextType,
  IAuth2LoginRequest,
  IAuth2TokenPayload,
} from "@/types/Auth2";
import { usePathname } from "next/navigation";
import { getAuthMode } from "@/config/authConfig";

// Context
const Auth2Context = createContext<IAuth2ContextType | null>(null);

export function useAuth2(): IAuth2ContextType {
  const ctx = useContext(Auth2Context);
  if (!ctx) {
    throw new Error("useAuth2 must be used within <Auth2Provider>");
  }
  return ctx;
}

// Provider
export function Auth2Provider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<IAuth2TokenPayload | undefined>(undefined);
  const [token, setToken] = useState<string | undefined>(undefined);
  const pathname = usePathname();

  // Login 
  const login = useCallback(async (credentials: IAuth2LoginRequest) => {
    const data = await apiLogin(credentials);
    setUser(data.user);
    setToken(data.access_token);
  }, []);

  //  Logout 
  const logout = useCallback(async () => {
    await apiLogout();
    setUser(undefined);
    setToken(undefined);
  }, []);

  // Effect 1: โหลดข้อมูลจาก localStorage ตอน mount
  useEffect(() => {
    const savedToken = getExternalToken();
    const savedUser = getExternalUserRaw();

    if (savedToken && savedUser) {
      try {
        setUser(JSON.parse(savedUser));
        setToken(savedToken);
      } catch {
        clearExternalStorage();
      }
    }
  }, []);

  // --- Effect 2: ตรวจสอบ expiry → auto refresh ---
  useEffect(() => {
    if (!token) return;

    if (isExternalTokenExpired(token)) {
      refreshExternalToken()
        .then((data) => {
          setToken(data.access_token);
        })
        .catch(() => {
          logout();
        });
    }
  }, [token, logout]);

  // --- Effect 3: Guard — redirect ไป login เฉพาะเมื่อ mode เป็น AUTH2 หรือ AUTO ---
  useEffect(() => {
    if (getAuthMode() === 'AAA') return;

    const isAuthPage = pathname.includes('/auth2');
    const isHealthPage = pathname.includes('/health');
    // ตรวจสอบทั้ง state และ localStorage (ป้องกัน race condition ตอน mount)
    const savedToken = getExternalToken();
    if (!isAuthPage && !isHealthPage && !token && !savedToken) {
      window.location.href = '/auth2/login';
    }
  }, [pathname, token]);

  // --- Context value ---
  const value = useMemo<IAuth2ContextType>(
    () => ({
      user,
      username: user?.name ?? user?.username,
      role: user?.role,
      token,
      isAuthenticated: !!token,
      login,
      logout,
    }),
    [user, token, login, logout],
  );

  return (
    <Auth2Context.Provider value={value}>{children}</Auth2Context.Provider>
  );
}
