"use client";

import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const ReportPageVariable = dynamic(
  () => import("./report"),
  { loading: () => <ComponentLoading />, ssr: false }
);

export default function ReportDynamic() {
  return <ReportPageVariable />;
}