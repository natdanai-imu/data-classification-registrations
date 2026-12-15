// src/app/applications/classification/bulkimport/BulkImportDynamic.tsx
"use client";
import dynamic from "next/dynamic";
import ComponentLoading from "@/components/util-components/loading/loading";

const BulkImportPageVariable = dynamic(
  () => import("@/app/applications/classification/bulkImport/BulkImport"),
  { loading: () => <ComponentLoading />, ssr: false }
);

export default function BulkImportDynamic() {
  return (
    <BulkImportPageVariable />
  );
}