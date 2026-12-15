"use client";

import { KeyOutlined, SafetyOutlined, UserOutlined, LockOutlined } from "@ant-design/icons";
import {
  Card,
  Col,
  Descriptions,
  Divider,
  Row,
  Spin,
  Table,
  Tag,
  Typography,
  Button,
} from "antd";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { useAuth2 } from "@/config/Auth2Context";
import { usePermission } from "@/config/PermissionContext";
import { getExternalToken } from "@/services/auth2.service";
import type { IAuth2TokenPayload } from "@/types/Auth2";
import { PERMISSION_ACTIONS } from "@/types/Permission";
import ChangePasswordModal from "@/components/shared-components/ChangePasswordModal";

const { Title, Text } = Typography;

export default function Auth2ProfilePage() {
  const router = useRouter();

  const { permissions, loading: permLoading } = usePermission();
  const auth2 = useAuth2();
  const user = auth2.user;
  const [claims, setClaims] = useState<{ type: string; value: string }[]>([]);
  const [changePwOpen, setChangePwOpen] = useState(false);

  useEffect(() => {
    const token = getExternalToken();
    if (!token) {
      router.replace("/auth2/login");
      return;
    }

    // Decode JWT claims from token (not from context, for display purposes)
    try {
      const payload: IAuth2TokenPayload = JSON.parse(atob(token.split(".")[1]));
      const claimList: { type: string; value: string }[] = [];
      for (const [key, val] of Object.entries(payload)) {
        if (key !== "iss" && key !== "aud" && key !== "exp" && key !== "iat") {
          claimList.push({ type: key, value: String(val) });
        }
      }
      const order = [
        "sub",
        "unique_name",
        "name",
        "role",
        "departmentCode",
        "email",
        "noEmail",
      ];
      const ordered = order
        .map((k) => claimList.find((c) => c.type === k))
        .filter(Boolean) as { type: string; value: string }[];
      const rest = claimList.filter((c) => !order.includes(c.type));
      setClaims([...ordered, ...rest]);
    } catch {
      setClaims([]);
    }
  }, [router]);

  const token = getExternalToken();
  const currentRole = auth2.role;

  if (!token) return null;

  const permData = PERMISSION_ACTIONS.map((action) => ({
    key: action as string,
    label: action as string,
    value: permissions?.[action] ?? false,
  }));

  return (
    <div style={{ maxWidth: 800, margin: "40px auto", padding: "0 16px" }}>
      <Card>
        {/*Avatar + Header*/}
        <div style={{ textAlign: "center", marginBottom: 24 }}>
          <div
            style={{
              width: 72,
              height: 72,
              borderRadius: "50%",
              background: "linear-gradient(135deg, #1677ff, #69b1ff)",
              display: "inline-flex",
              alignItems: "center",
              justifyContent: "center",
              marginBottom: 12,
            }}
          >
            <UserOutlined style={{ fontSize: 36, color: "#fff" }} />
          </div>
          <Title level={3} style={{ margin: 0 }}>
            {user?.name || "-"}
          </Title>
          <Text type="secondary">
            <SafetyOutlined style={{ marginRight: 4 }} />
            Auth2 Authentication Service
          </Text>
        </div>

        <Divider />

        {/* User Profile */}
        {user && (
          <>
            <Title level={5}>
              <UserOutlined style={{ marginRight: 8 }} />
              User Profile
            </Title>
            <Descriptions
              column={1}
              bordered
              size="small"
              style={{ marginBottom: 24 }}
            >
              <Descriptions.Item label="Username">
                {user.username || "-"}
              </Descriptions.Item>
              <Descriptions.Item label="Full Name">
                {user.name || "-"}
              </Descriptions.Item>
              <Descriptions.Item label="Email">
                {user.email || "-"}
              </Descriptions.Item>
              <Descriptions.Item label="Role">
                <Tag
                  color={
                    currentRole === "Admin"
                      ? "red"
                      : currentRole === "Maker"
                        ? "blue"
                        : currentRole === "Checker"
                          ? "orange"
                          : currentRole === "BUHead"
                            ? "purple"
                            : currentRole === "Auditor"
                              ? "cyan"
                              : currentRole === "Viewer"
                                ? "green"
                                : "default"
                  }
                >
                  {currentRole || "-"}
                </Tag>
              </Descriptions.Item>
              <Descriptions.Item label="Department Code">
                {user.departmentCode || "-"}
              </Descriptions.Item>
            </Descriptions>
            <div style={{ textAlign: "right", marginTop: 12 }}>
              <Button
                icon={<LockOutlined />}
                onClick={() => setChangePwOpen(true)}
              >
                เปลี่ยนรหัสผ่าน
              </Button>
            </div>
          </>
        )}

        {/* Permissions */}
        <Title level={5}>
          <KeyOutlined style={{ marginRight: 8 }} />
          My Permissions
          {currentRole && (
            <Text style={{ fontSize: 13, marginLeft: 8 }} type="secondary">
              (Role: {currentRole})
            </Text>
          )}
        </Title>
        <Spin spinning={permLoading}>
          <Row gutter={[16, 8]} style={{ marginBottom: 24 }}>
            {permData.map((item) => (
              <Col key={item.key} xs={12} sm={8} md={6}>
                <Card
                  size="small"
                  styles={{
                    body: { padding: "8px 12px" },
                  }}
                >
                  <div style={{ textAlign: "center" }}>
                    <div
                      style={{
                        fontSize: 20,
                        marginBottom: 4,
                        color: item.value ? "#52c41a" : "#ff4d4f",
                      }}
                    >
                      {item.value ? " Allowed" : "  Denied"}
                    </div>
                    <Text code style={{ fontSize: 11 }}>
                      {item.key}
                    </Text>
                  </div>
                </Card>
              </Col>
            ))}
          </Row>
        </Spin>

        {/* JWT Claims */}
        <Title level={5}>
          <SafetyOutlined style={{ marginRight: 8 }} />
          JWT Claims
        </Title>
        <Table
          dataSource={claims}
          columns={[
            {
              title: "Claim Type",
              dataIndex: "type",
              key: "type",
              render: (v: string) => <Text code>{v}</Text>,
            },
            {
              title: "Claim Value",
              dataIndex: "value",
              key: "value",
            },
          ]}
          rowKey="type"
          pagination={false}
          size="small"
          bordered
        />
      </Card>
      <ChangePasswordModal
        open={changePwOpen}
        onClose={() => setChangePwOpen(false)}
      />
    </div>
  );
}
