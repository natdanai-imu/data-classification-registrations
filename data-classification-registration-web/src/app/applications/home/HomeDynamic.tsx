"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const HomePageVarible = dynamic(
    () => import("@/components/shared-components/Home/Home"),
    { loading: () => <ComponentLoading />, ssr: false }
);
export default function HomePage() {
    return (
        <HomePageVarible />
    );
}
