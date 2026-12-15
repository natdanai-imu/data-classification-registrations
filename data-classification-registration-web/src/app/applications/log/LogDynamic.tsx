"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const LogPageVariable = dynamic(
    () => import("@/app/applications/log/log"),
    { loading: () => <ComponentLoading />, ssr: false }
);

export default function LogDynamic() {
    return (
        <LogPageVariable />
    );
}