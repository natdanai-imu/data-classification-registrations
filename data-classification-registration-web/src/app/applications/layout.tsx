"use client";
// import 'antd/dist/reset.css';
// import "@ant-design/v5-patch-for-react-19";
import "react-perfect-scrollbar/dist/css/styles.css";
// import "../../../src/app/globals.css";
// import "../../styles/common.css";
// import "../../styles/sweetalert2.css";
import LayoutComponent from "@/components/layout-components/Layout";
import { useEffect } from "react";
import MasterDataProvider from "@/config/MasterDataContext";

export default function PageLayout({ children }: { children: React.ReactNode }) {
    return (
        <>
            {/* TODO Lodaing Master Data */}
            <MasterDataProvider>
                <LayoutComponent>{children}</LayoutComponent>
            </MasterDataProvider>
        </>

    );
}
