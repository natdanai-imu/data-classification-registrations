'use client';
import dayjs from 'dayjs';
import isToday from 'dayjs/plugin/isToday';
import isEmpty from 'lodash/isEmpty';
import { usePathname } from 'next/navigation';
import { createContext, type ReactNode, useCallback, useContext, useEffect, useMemo, useState, useRef } from 'react';
import { useAuth, AuthProvider, AuthProviderProps } from 'react-oidc-context';
import type { IOIDCUser, IProfile } from '@/types/AuthOIDC';
import { clearStore } from '@/utils/clearStore';
import { env } from "next-runtime-env";
import { authOidcConfig } from '@/auth/userManager';
import { isAuth2Enabled, getLoginPath, getAuthPaths } from '@/config/authConfig';
import { closeLoadding, openLoaddingFullScreen } from '@/utils/pageLoadding';

dayjs.extend(isToday);

//Types 
type EmployeeAuth = {
    businessCode?: string;
    businessName?: string;
    description?: string;
    email?: string;
    empCode?: string;
    level?: number;
    name?: string;
    parentCode?: string;
    segmentCode?: string;
    segmentName?: string;
    telNo?: any;
    tier?: string;
};

type authUserContextType = {
    profile: IProfile | undefined;
    username: string | undefined;
    role: string | undefined;
    AuthUserAction: object;
    employee?: EmployeeAuth;
    token?: string;
};

const authContextDefaultValues: authUserContextType = {
    profile: undefined,
    username: '',
    role: '',
    AuthUserAction: {},
    employee: {},
    token: ''
};

export const AuthUserContext = createContext<authUserContextType>(authContextDefaultValues);

export function useAuthUserContext() {
    return useContext(AuthUserContext);
}

/**
 * 1. AuthLogicManager - ควบคุม Logic การเช็คและ Refresh Token
 */
const AuthLogicManager = ({ children, setToken, setProfile, setUsername, setRole, setEmployee }: any) => {
    const authAAA = useAuth();
    const currentPage = usePathname();
    const isRefreshing = useRef(false);
    const prefix_localstore = `oidc.user:${env('NEXT_PUBLIC_OIDC_DOMAIN')}:${env('NEXT_PUBLIC_OIDC_CLIENT_ID')}`;

    // เช็คว่า Token ใกล้หมดอายุหรือยัง (เหลือ < 2 นาที)
    const isTokenExpiringSoon = useCallback((authData: any) => {
        if (!authData?.user?.expires_at) return false; // ถ้าไม่มี user/token ไม่ต้องรีเฟรช (เดี๋ยวจะโดนเตะไปหน้า login)
        const currentTime = Math.floor(Date.now() / 1000);
        const timeLeft = authData.user.expires_at - currentTime;
        return timeLeft <= 120;
    }, []);

    const handleRefresh = useCallback(async () => {
        // ถ้ากำลังรีเฟรชอยู่ (Lock) ให้ข้ามเลย
        if (isRefreshing.current) return;

        try {
            console.log('--- Triggering Silent Refresh ---');
            isRefreshing.current = true; // Lock

            if (authAAA && typeof authAAA.signinSilent === 'function') {
                if (env('NEXT_PUBLIC_ENVNAME') !== 'local') {
                    openLoaddingFullScreen("Refreshing Session...");
                    await authAAA.signinSilent();
                    console.log('Token refreshed successfully');
                }
            }
        } catch (error) {
            console.error('Token refresh failed:', error);
        } finally {
            closeLoadding();
            // ปลดล็อกหลังจากผ่านไป 10 วินาที เพื่อป้องกันจังหวะหน่วงที่อาจทำให้เกิดลูป
            setTimeout(() => {
                isRefreshing.current = false;
            }, 10000);
        }
    }, [authAAA]);

    // Effect 1: จัดการ Silent Refresh (Monitor เฉพาะตอนโหลดเสร็จและเวลาเปลี่ยน)
    // biome-ignore lint/correctness/useExhaustiveDependencies: <explanation>
    useEffect(() => {
        const isAuthPage = currentPage.includes('/auth') || currentPage.includes('/health');

        if (!isAuthPage && !authAAA.isLoading) {
            if (isTokenExpiringSoon(authAAA)) {
                handleRefresh();
            }
        }
    }, [authAAA.isLoading, authAAA.user?.expires_at, currentPage, handleRefresh, isTokenExpiringSoon]);

    // Effect 2: Sync ข้อมูลจาก LocalStorage/Auth Context เข้าสู่ App State
    // biome-ignore lint/correctness/useExhaustiveDependencies: <explanation>
    useEffect(() => {
        // ถ้าใช้ AUTH2 หรือ AUTO mode:
        if (isAuth2Enabled()) {
            //  redirect หน้า AAA auth → ไป Auth2 login
            if (currentPage.includes('/auth') && !currentPage.includes('/auth2')) {
                window.location.href = '/auth2/login';
            }
            return;
        }

        const authStore = localStorage.getItem(prefix_localstore);
        const empStore = localStorage.getItem('employee');

        // ถ้าไม่มีข้อมูลและไม่ใช่หน้า Auth ให้ Logout
        const authPaths = getAuthPaths();
        if (!authPaths.some(p => currentPage.includes(p))) {
            if (!authStore || !empStore) {
                // ★ ตรวจ Auth2 token ด้วย — เผื่อ login ผ่าน Auth2 ตอน mode=AAA
                const a2Token = localStorage.getItem('auth2_token');
                if (!a2Token) {
                    clearStore();
                    sessionStorage.clear();
                    window.location.href = getLoginPath();
                    return;
                }
            }
        }

        // เมื่อได้ข้อมูลใหม่มา (จาก login หรือ refresh) ให้อัปเดต Context
        if (authStore) {
            try {
                const oidcData: IOIDCUser = JSON.parse(authStore);
                const profile = oidcData.profile;
                const profileName = isEmpty(profile.name_th) ? profile.name : profile.name_th;

                setProfile(profile);
                setUsername(profileName);
                setRole('RM');
                setToken(oidcData.access_token);

                if (empStore) {
                    setEmployee(JSON.parse(empStore));
                }
            } catch (e) {
                console.error("Failed to parse auth data", e);
            }
        } else if (localStorage.getItem('auth2_token')) {
            // เผื่อ login ผ่าน Auth2 (ขณะ mode=AAA)
            try {
                const a2UserRaw = localStorage.getItem('auth2_user');
                if (a2UserRaw) {
                    const a2User = JSON.parse(a2UserRaw);
                    setProfile({ name: a2User.name, name_th: a2User.name });
                    setUsername(a2User.name);
                    setRole(a2User.role);
                    setToken(localStorage.getItem('auth2_token'));
                    setEmployee({ name_th: a2User.name, position_name: a2User.role });
                }
            } catch (e) {
                console.error("Failed to parse Auth2 user data", e);
            }
        }
    }, [authAAA.user, currentPage, prefix_localstore, setProfile, setUsername, setRole, setToken, setEmployee]);

    return <>{children}</>;
};

/**
 * 2. Main Provider - ตัวที่ครอบทั้ง App
 */
const AuthUserProvider = ({ children }: { children: ReactNode }) => {
    const [profile, setProfile] = useState<IProfile>();
    const [employee, setEmployee] = useState<EmployeeAuth>({});
    const [username, setUsername] = useState<string | undefined>('');
    const [token, setToken] = useState('');
    const [role, setRole] = useState<string | undefined>('');

    const oidcConfig: AuthProviderProps = authOidcConfig;

    const value = useMemo(
        () => ({ profile, username, role, AuthUserAction: {}, employee, token }),
        [profile, username, role, employee, token]
    );

    return (
        <AuthProvider {...oidcConfig}>
            <AuthLogicManager
                setToken={setToken}
                setProfile={setProfile}
                setUsername={setUsername}
                setRole={setRole}
                setEmployee={setEmployee}
            >
                <AuthUserContext.Provider value={value}>
                    {children}
                </AuthUserContext.Provider>
            </AuthLogicManager>
        </AuthProvider>
    );
};

export default AuthUserProvider;