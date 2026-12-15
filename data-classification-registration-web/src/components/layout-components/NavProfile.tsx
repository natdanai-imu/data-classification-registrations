"use client";

import "react-perfect-scrollbar/dist/css/styles.css";
import "../../../src/app/globals.css";
import "../../styles/common.css";
import "../../styles/sweetalert2.css";
import {
  BankOutlined,
  LogoutOutlined,
  UserOutlined,
} from "@ant-design/icons";
import { Dropdown, type MenuProps } from "antd";
import type React from "react";
import { useAuth } from "react-oidc-context";
import { useAuth2 } from "@/config/Auth2Context";
import { isAuth2Enabled } from "@/config/authConfig";
import { clearStore } from "@/utils/clearStore";
// import ProfileAvatar from "../shared-components/Avatar/ProfileAvatar";
import {
  closeLoadding,
  openLoadding,
  openLoadingLogout,
} from "@/utils/pageLoadding";

type NavProfileProps = {
    roleDisplay?: React.ReactNode;
};

const NavProfile: React.FC<NavProfileProps> = () => {
  const empStore: any =
    typeof window !== "undefined"
      ? localStorage.getItem("employee")
        ? JSON.parse(localStorage.getItem("employee") || "")
        : null
      : null;
  const auth = useAuth();
  const auth2 = useAuth2();
  const a2Token =
    typeof window !== "undefined" ? localStorage.getItem("auth2_token") : null;

  const onClickLogOut = () => {
    openLoadingLogout("Signing Out");
    //  ถ้ามี Auth2 token หรือเป็น AUTH2/AUTO mode → logout ผ่าน Auth2
    if (isAuth2Enabled() || a2Token) {
      auth2.logout().then(() => {
        clearStore();
        sessionStorage.clear();
        window.location.href = "/auth2/login";
      });
    } else {
      auth.signoutRedirect().then(() => {
        clearStore();
      });
    }
  };

  const items: MenuProps["items"] = [
    ...(a2Token
      ? [
          {
            key: "profile",
            onClick: () => {
              window.location.href = "/auth2/profile";
            },
            label: (
              <span>
                <UserOutlined className="mr-3" />
                <span className="font-weight-normal">Profile</span>
              </span>
            ),
          },
        ]
      : []),
    {
      key: "1",
      onClick: onClickLogOut,
      label: (
        <span>
          <LogoutOutlined className="mr-3" />
          <span className="font-weight-normal">Sign Out / ออกจากระบบ</span>
        </span>
      ),
    },
  ];

  return (
    <Dropdown placement="bottomRight" menu={{ items }} trigger={["click"]}>
      <div className="nav-profile-header cursor-pointer pr-3">
        <div className="flex">
          <div className="pl-2" style={{ lineHeight: 1, minWidth: 130 }}>
            <h4 className="mb-0 mt-3 text-name-profile">
              {empStore?.name_th || (isAuth2Enabled() ? auth2.user?.name || auth2.user?.username : "-") || "-"}
            </h4>
            <span className="text-name-profile text-[12px] opacity-80">
              {empStore?.position_name || (isAuth2Enabled() ? auth2.user?.departmentCode : "-") || "-"}
            </span>
          </div>
        </div>
      </div>
    </Dropdown>
  );
};

export default NavProfile;