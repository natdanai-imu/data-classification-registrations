'use client';
import LogInAAA from "@/components/shared-components/LoginAAA";
import { env } from "next-runtime-env";
import { useRouter } from "next/navigation";
import React, { useEffect, useState, useCallback } from "react";
import { closeLoadding } from "@/utils/pageLoadding";

export default function Page() {
    const router = useRouter();
    const [isCheckAuth, setisCheckAuth] = useState(false);
    const auth =
        typeof window !== "undefined"
            ? localStorage.getItem(
                `oidc.user:${env("NEXT_PUBLIC_OIDC_DOMAIN")}:${env(
                    "NEXT_PUBLIC_OIDC_CLIENT_ID"
                )}`
            )
            : null;

    const checkAuth = useCallback(async () => {
        if (auth) {
            router.replace("/applications/home");
            return;
        }
        setisCheckAuth(true);
        closeLoadding();
    }, [auth, router.replace])

    useEffect(() => {
        checkAuth()
    }, [checkAuth]);

    return <>{isCheckAuth && <LogInAAA />}</>;
}
