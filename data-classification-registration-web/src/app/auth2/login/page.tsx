"use client";

import { useRouter } from "next/navigation";
import { useEffect, useRef } from "react";
import LoginExternal from "@/components/shared-components/LoginExternal";
import { useAuth2 } from "@/config/Auth2Context";

export default function Auth2LoginPage() {
  const { isAuthenticated } = useAuth2();
  const router = useRouter();
  const redirected = useRef(false);

  useEffect(() => {
    if (isAuthenticated && !redirected.current) {
      redirected.current = true;
      router.replace("/applications/home");
    }
  }, [isAuthenticated, router]);

  // ถ้า authenticated แล้วไม่ต้องแสดงหน้า login
  if (isAuthenticated) return null;

  return <LoginExternal />;
}
