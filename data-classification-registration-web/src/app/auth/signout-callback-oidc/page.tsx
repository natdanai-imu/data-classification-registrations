"use client";
import { useRouter } from "next/navigation";
import React, { useEffect } from "react";
import { clearStore } from "@/utils/clearStore";

type Props = {};

// biome-ignore lint/correctness/noEmptyPattern: <explanation>
export default function SignOutPage({ }: Props) {
    const router = useRouter();
    useEffect(() => {
        clearStore();
        router.replace("/auth/login");
    }, [router.replace]);

    return <div></div>;
}
