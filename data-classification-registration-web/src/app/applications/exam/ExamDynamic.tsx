"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const ExamPageVariable = dynamic(
    () => import("@/app/applications/exam/exam"),
    { loading: () => <ComponentLoading />, ssr: false }
);
export default function ExamPage() {
    return (
        <ExamPageVariable />
    );
}