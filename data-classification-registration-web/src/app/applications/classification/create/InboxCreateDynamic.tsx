"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const ClassificationCreatePageVariable = dynamic(
    () => import("@/app/applications/classification/create/create"),
    { loading: () => <ComponentLoading />, ssr: false }
);

export default function ClassificationCreateDynamic() {
    return (
        <ClassificationCreatePageVariable />
    );
}