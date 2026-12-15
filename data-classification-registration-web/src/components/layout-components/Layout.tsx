'use client';
import "react-perfect-scrollbar/dist/css/styles.css";
import "../../../src/app/globals.css";
import "../../styles/common.css";
import "../../styles/sweetalert2.css";
import { ExclamationCircleOutlined, MenuFoldOutlined, MenuUnfoldOutlined, UserOutlined } from '@ant-design/icons';
import { Avatar, Button, Divider, Drawer, Flex, Grid, Layout, Popover, Tooltip } from 'antd';
import Image from 'next/image';
import { env } from 'next-runtime-env';
import React, { type ReactElement, type ReactNode, useCallback, useEffect, useState } from 'react';
import PerfectScrollbar from 'react-perfect-scrollbar';
import { useDispatch, useSelector } from 'react-redux';
import { baseTheme } from '@/config/ThemeConfig';
import { defaultValueLayout } from '@/redux/features/responsive-slice';
import { toggleNav, toggleNavMobile } from '@/redux/features/theme-slice';
import type { AppDispatch, RootState } from '@/redux/store';
import utils from '@/utils';
import MenuComponent from './Menu';
import NavProfile from './NavProfile';
import { setApplicationPermission } from "@/redux/features/applicationPermissionSlice";

const { Header, Sider, Content, Footer } = Layout;
const { useBreakpoint } = Grid;

interface Props {
  children: ReactNode;
}

export default function LayoutComponent({ children }: Props): ReactElement {
  const empStore = React.useMemo(() => {
    if (typeof window === 'undefined') return null;
    const data = localStorage.getItem('employee');
    return data ? JSON.parse(data) : null;
  }, []);
  const isMobile = !utils.getBreakPoint(useBreakpoint()).includes('lg');
  const dispatch = useDispatch<AppDispatch>();
  const theme = useSelector((state: RootState) => state.theme.value);
  const [isRender, setIsRender] = useState(false);
  const [roleName, setRoleName] = useState('');
  const [permission, setPermission] = useState<any>([]);

  React.useEffect(() => {
    if (Array.isArray(empStore?.role)) {
      const role = empStore?.role?.find((item: any) => item.includes("appraisal-map"));
      setRoleName(role?.replace("appraisal-map.", "") || "");
    } else {
      setRoleName((empStore?.role || "").replace("appraisal-map.", "") || "");
    }
    if (Array.isArray(empStore?.permission)) {
      const permissionArr = empStore.permission
        .filter((item: string) => item.includes("appraisal-map."))
        .map((item: string) => item.replace("appraisal-map.", ""));
      console.log(permissionArr)
      setPermission(permissionArr);
    } else {
      const arr = [(empStore?.role || "").replace("appraisal-map.", "")];
      setPermission(arr);
    }
    dispatch(setApplicationPermission({
      permissions: empStore?.permission ?? [],
    }));
  }, [empStore, dispatch]);

  const toggleNavBar = useCallback(() => {
    dispatch(toggleNav(!theme?.navCollapsed));
  }, [dispatch, theme?.navCollapsed]);

  const toggleBarNavMobile = useCallback(() => {
    dispatch(toggleNavMobile(!theme?.navMobile));
  }, [dispatch, theme?.navMobile]);

  useEffect(() => {
    setIsRender(true);
    dispatch(defaultValueLayout());
    dispatch(toggleNav(true));
  }, [dispatch]);

  return isRender ? (
    <Layout>
      <Header
        className="header-nav app-header"
        style={{
          top: 0,
          zIndex: 5,
          width: '100%',
          display: 'flex',
          alignItems: 'center',
          paddingLeft: 0,
          height: 64
        }}
      >
        <div className="app-header-wrapper">
          <div className="nav w-full">
            <div className="nav-left">
              {!isMobile ? (
                <Flex
                  align="center" // จัดให้ทุกอย่างอยู่ตรงกลางแนวแกน Y
                  justify="start"
                  className="px-4 py-2"
                  gap={16} // ระยะห่างระหว่าง Button กับโลโก้
                >
                  <Button
                    type="text"
                    icon={theme?.navCollapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
                    onClick={() => toggleNavBar()}
                    className="p-0"
                    style={{
                      fontSize: 16,
                    }}
                  />

                  <Flex align="center" gap={8}>
                    <Image
                      src="/images/logo-fish.png"
                      alt="Logo"
                      width={45}
                      height={45}
                    />
                    <div className="text-primary text-[22px]">
                      {env("NEXT_PUBLIC_APPNAME")}
                    </div>
                  </Flex>
                </Flex>
              ) : (
                <div className="text-center">
                  <Button
                    type="text"
                    className="float-left mt-2 ml-1"
                    icon={theme?.navMobile ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
                    onClick={() => toggleBarNavMobile()}
                    style={{
                      fontSize: '16px'
                    }}
                  />
                  <div>
                    <Flex justify="start">
                      <Image
                        src="/images/logo-fish.png"
                        alt="Landscape picture"
                        width={40}
                        height={40}
                        className="mt-1 ml-2"
                      />
                      <div className="text-primary text-[16px]  ml-2 " style={{ width: 270 }}>
                        {env("NEXT_PUBLIC_APPNAME")}
                      </div>
                    </Flex>
                  </div>
                </div>
              )}
            </div>
            <div className="nav-right">
              <Flex
                align="center"
                justify="end"
                gap={16}
                className="nav-right px-4"
              >
                {/* Role / Permission */}
                <Popover
                  content={
                    <Flex>
                      <div className={"p-2"}>
                        <div>AAA Permission</div>
                        <div style={{ width: 450, height: 300, overflow: 'scroll', color: 'crimson', backgroundColor: "#f1f1f1" }}>
                          <pre className={"pl-2"}>
                            {Array.isArray(empStore?.permission) ? empStore?.permission?.join('\n') : null}
                          </pre>
                        </div>
                      </div>
                    </Flex>
                  }
                  title="Permission"
                  trigger="contextMenu"
                >
                  <h4 className="m-0 text-slate-500">
                    {roleName ? (
                      <Tooltip title="Role" placement="left">
                        <span className="uppercase font-medium">{roleName}</span>
                      </Tooltip>
                    ) : (
                      <Tooltip title="Role Not Found" placement="left">
                        <ExclamationCircleOutlined className="text-[16px] text-slate-400" />
                      </Tooltip>
                    )}
                  </h4>
                </Popover>

                {/* Divider */}
                <Divider orientation="vertical" className="h-6 m-0" />

                {/* Profile */}
                <NavProfile />
              </Flex>
            </div>
          </div>
        </div>
      </Header>
      <PerfectScrollbar
        style={{
          height: 'calc(100vh)'
        }}
      >
        <Layout hasSider>
          {isMobile ? (
            <Drawer
              title="Menu"
              placement="left"
              open={theme?.navMobile}
              onClose={() => toggleBarNavMobile()}
              styles={{ wrapper: { width: 230 }, body: { padding: 0 } }}
            >
              <MenuComponent onNavigate={() => toggleBarNavMobile()} />
            </Drawer>
          ) : (
            <Sider
              theme="light"
              width={220}
              trigger={null}
              collapsible
              collapsed={theme?.navCollapsed}
              collapsedWidth={55}
              style={{
                overflow: 'auto',
                height: '100vh',
                position: 'fixed',
                left: 0,
                top: 0,
                bottom: 0
              }}
            >
              <PerfectScrollbar
                style={{
                  height: '100vh',
                  borderInlineEnd: '1px solid rgba(5, 5, 5, 0.06)'
                }}
              >
                <div
                  className="text-center font-bold header-nav"
                  style={{
                    height: baseTheme.components?.Layout?.headerHeight,
                    paddingLeft: 10,
                    paddingRight: 10
                  }}
                ></div>
                <MenuComponent isOpenMenu={!theme?.navCollapsed} />
              </PerfectScrollbar>
            </Sider>
          )}
          <Content
            style={{
              // padding: "13px 17px",
              padding: '17px 20px',
              minHeight: 280,
              overflow: 'initial',
              marginLeft: isMobile ? 0 : theme?.navCollapsed ? 50 : 220,
              marginTop: 64
            }}
          >
            {children}
            {/*<div style={{ height: 100 }}></div>*/}
          </Content>
        </Layout>
      </PerfectScrollbar>
    </Layout>
  ) : (
    // biome-ignore lint/complexity/noUselessFragments: <explanation>
    <></>
  );
}
