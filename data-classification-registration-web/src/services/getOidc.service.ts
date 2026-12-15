import { env } from "next-runtime-env";

export const getOidc = () => {
    return typeof window !== "undefined" ? localStorage.getItem(`oidc.user:${env("NEXT_PUBLIC_OIDC_DOMAIN")}:${env("NEXT_PUBLIC_OIDC_CLIENT_ID",)}`,) : null;
}