"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const DestructionPageVariable = dynamic(
    () => import("@/app/applications/destruction/destruction"),
    { loading: () => <ComponentLoading />, ssr: false }
);

export default function DestructionDynamic() {
    return (
        <DestructionPageVariable />
    );
}