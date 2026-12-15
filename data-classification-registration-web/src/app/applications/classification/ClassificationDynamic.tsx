"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const ClassificationPageVariable = dynamic(
    () => import("@/app/applications/classification/Classification"),
    { loading: () => <ComponentLoading />, ssr: false }
);

export default function InboxDynamic() {
    return (
        <ClassificationPageVariable />
    );
}