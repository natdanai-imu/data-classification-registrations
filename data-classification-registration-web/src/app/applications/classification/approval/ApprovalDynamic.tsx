"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const ApprovalPageVariable = dynamic(
    () => import("@/app/applications/classification/approval/approval"),
    { loading: () => <ComponentLoading />, ssr: false }
);

export default function ExamPage() {
    return (
        /* 💡 ป้อนฟังก์ชันว่าง () => {} หรือคำสั่งถอยกลับ browser ไปซัพพอร์ตพร็อพ */
        <ApprovalPageVariable onBack={() => window.history.back()} />
    );
}