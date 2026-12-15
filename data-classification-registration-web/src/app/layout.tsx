// import "@ant-design/v5-patch-for-react-19";
import type { Metadata } from "next";
import { chakraPetch, notoSansThai, kanit } from "./fonts";
import Script from "next/script";
import "./globals.css";
import "../styles/common.css";
import "../styles/sweetalert2.css";
import "../styles/MarkerCluster.Default.css";
// import 'antd/dist/reset.css'; // reset style ของ antd v5
import AuthUserProvider from "@/config/AuthUserContext";
import { Auth2Provider } from "@/config/Auth2Context";
import { PermissionProvider } from "@/config/PermissionContext";
import { AuthProvider, AuthProviderProps } from "react-oidc-context";
import StoreProvider from "./StoreProvider";
import { AntdRegistry } from "@ant-design/nextjs-registry";
import { App as AntdApp } from "antd";
import { PublicEnvScript, env } from "next-runtime-env";

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    // chakraPetch
    <html lang="en" className={kanit.variable}>
      <head>
        <title>{env("NEXT_PUBLIC_APPNAME")}</title>
        <meta name="description" content={env("NEXT_PUBLIC_APPNAME")} />
        <PublicEnvScript />
      </head>
      <body>
        <StoreProvider>
          <PublicEnvScript />
          <AuthUserProvider>
            <Auth2Provider>
              <PermissionProvider>
                <AntdRegistry>
                  <AntdApp>{children}</AntdApp>
                </AntdRegistry>
              </PermissionProvider>
            </Auth2Provider>
          </AuthUserProvider>
        </StoreProvider>
      </body>
    </html>
  );
}
