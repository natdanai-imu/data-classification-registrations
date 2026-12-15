"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const DashboardPageVariable = dynamic(
    () => import("@/app/applications/dashboard/dashboard"),
    { loading: () => <ComponentLoading />, ssr: false }
);

export default function DashboardDynamic() {
    return (
        <DashboardPageVariable />
    );
}