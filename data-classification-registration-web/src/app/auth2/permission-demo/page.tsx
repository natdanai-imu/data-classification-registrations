"use client";

import {
  Card,
  Col,
  Divider,
  Row,
  Typography,
  Button,
  Table,
  Tag,
  Alert,
  Input,
  Switch,
  Space,
  Descriptions,
} from "antd";
import {
  UserOutlined,
  SafetyOutlined,
  KeyOutlined,
  PlusOutlined,
  DeleteOutlined,
  CheckOutlined,
  CloseOutlined,
  EyeOutlined,
} from "@ant-design/icons";
import { usePermission } from "@/config/PermissionContext";
import { useAuth2 } from "@/config/Auth2Context";
import PermissionGuard from "@/components/auth2/PermissionGuard";
import { PERMISSION_ACTIONS } from "@/types/Permission";

const { Title, Text, Paragraph } = Typography;

/**
 * ตัวอย่างการใช้งาน Permission ในหน้าบ้าน
 * แสดง 3 รูปแบบ:
 *   1. แสดง/ซ่อน UI elements
 *   2. Disabled elements
 *   3. Fallback content
 */
export default function PermissionDemoPage() {
  const { can, permissions, role, loading } = usePermission();
  const auth2 = useAuth2();

  if (!auth2.isAuthenticated) {
    return (
      <div style={{ maxWidth: 600, margin: "40px auto" }}>
        <Alert
          message="กรุณาเข้าสู่ระบบ"
          description="ต้อง login ก่อนถึงจะดูตัวอย่าง Permission ได้"
          type="warning"
          showIcon
        />
      </div>
    );
  }

  return (
    <div style={{ maxWidth: 960, margin: "40px auto", padding: "0 16px" }}>
      {/* ============================================ */}
      {/* HEADER */}
      {/* ============================================ */}
      <Card>
        <div style={{ textAlign: "center", marginBottom: 16 }}>
          <SafetyOutlined style={{ fontSize: 40, color: "#1677ff" }} />
          <Title level={3} style={{ margin: "8px 0 0" }}>
            Permission System — ตัวอย่างการใช้งาน
          </Title>
          <Text type="secondary">
            Role ปัจจุบัน:{" "}
            <Tag
              color={
                role === "Admin"
                  ? "red"
                  : role === "Maker"
                    ? "blue"
                    : role === "Checker"
                      ? "orange"
                      : role === "BUHead"
                        ? "purple"
                        : role === "Auditor"
                          ? "cyan"
                          : "green"
              }
            >
              {role || "-"}
            </Tag>{" "}
            | User: {auth2.username}
          </Text>
        </div>
      </Card>

      {/* ============================================ */}
      {/* Permission Summary */}
      {/* ============================================ */}
      <Card style={{ marginTop: 16 }}>
        <Title level={5}>
          <KeyOutlined style={{ marginRight: 8 }} />
          สิทธิ์ที่มี
        </Title>
        <Row gutter={[8, 8]}>
          {PERMISSION_ACTIONS.map((action) => (
            <Col key={action} xs={24} sm={12} md={8} lg={6}>
              <Card size="small" styles={{ body: { padding: "8px 12px" } }}>
                <div
                  style={{
                    display: "flex",
                    alignItems: "center",
                    gap: 8,
                    justifyContent: "space-between",
                  }}
                >
                  <Text code style={{ fontSize: 11 }}>
                    {action}
                  </Text>
                  {permissions?.[action] ? (
                    <Tag icon={<CheckOutlined />} color="success">
                      Allowed
                    </Tag>
                  ) : (
                    <Tag icon={<CloseOutlined />} color="error">
                      Denied
                    </Tag>
                  )}
                </div>
              </Card>
            </Col>
          ))}
        </Row>
      </Card>

      {/* ============================================ */}
      {/* EXAMPLE 1: แสดง/ซ่อน UI (mode="hidden") */}
      {/* ============================================ */}
      <Card style={{ marginTop: 16 }}>
        <Title level={5}>
          <EyeOutlined style={{ marginRight: 8 }} />
          รูปแบบที่ 1: แสดง/ซ่อน UI (mode="hidden")
        </Title>
        <Text type="secondary">
          ใช้ <Text code>{`<PermissionGuard action="xxx">`}</Text> เพื่อแสดง UI
          เฉพาะเมื่อมีสิทธิ์
        </Text>

        <Divider />

        <Row gutter={16}>
          <Col span={12}>
            <PermissionGuard action="canRegisterUser">
              <Button type="primary" icon={<PlusOutlined />}>
                สร้างผู้ใช้ใหม่
              </Button>
            </PermissionGuard>
            <div style={{ marginTop: 8 }}>
              <Text type="secondary" style={{ fontSize: 12 }}>
                canRegisterUser: {can("canRegisterUser") ? "✅" : "❌"}
              </Text>
            </div>
          </Col>
          <Col span={12}>
            <PermissionGuard action="editDeleteData">
              <Button danger icon={<DeleteOutlined />}>
                ลบข้อมูล
              </Button>
            </PermissionGuard>
            <div style={{ marginTop: 8 }}>
              <Text type="secondary" style={{ fontSize: 12 }}>
                editDeleteData: {can("editDeleteData") ? "✅" : "❌"}
              </Text>
            </div>
          </Col>
        </Row>

        <Divider />

        <Text strong>ซ่อนทั้ง Section:</Text>
        <Paragraph type="secondary">
          {`<PermissionGuard action="auditLog">`}
          <br />
          {`  <div>...</div>  💡 เฉพาะ Admin/Checker/Auditor ถึงเห็น`}
          <br />
          {`</PermissionGuard>`}
        </Paragraph>

        {/* ตัวอย่าง: แสดง Audit Log section เฉพาะ role ที่มีสิทธิ์ */}
        <PermissionGuard action="auditLog">
          <Alert
            message="Audit Log Section"
            description="เฉพาะ Admin, Checker, Auditor เท่านั้นที่เห็นส่วนนี้"
            type="info"
            showIcon
            icon={<EyeOutlined />}
            style={{ background: "#e6f4ff" }}
          />
        </PermissionGuard>
      </Card>

      {/* ============================================ */}
      {/* EXAMPLE 2: Disabled (mode="disabled") */}
      {/* ============================================ */}
      <Card style={{ marginTop: 16 }}>
        <Title level={5}>
          <CloseOutlined style={{ marginRight: 8 }} />
          รูปแบบที่ 2: Disabled Elements (mode="disabled")
        </Title>
        <Text type="secondary">
          แสดง UI แต่ disable การกรอก/คลิก เมื่อไม่มีสิทธิ์
        </Text>

        <Divider />

        <Row gutter={[16, 16]}>
          <Col span={8}>
            <Text strong>Input</Text>
            <div style={{ marginTop: 4 }}>
              <PermissionGuard action="dataEntry" mode="disabled">
                <Input placeholder="กรอกข้อมูล..." />
              </PermissionGuard>
            </div>
            <Text type="secondary" style={{ fontSize: 11 }}>
              dataEntry: {can("dataEntry") ? "✅" : "❌"}
            </Text>
          </Col>
          <Col span={8}>
            <Text strong>Switch</Text>
            <div style={{ marginTop: 4 }}>
              <PermissionGuard action="approveRejectReturn" mode="disabled">
                <Switch checkedChildren="อนุมัติ" unCheckedChildren="ไม่อนุมัติ" />
              </PermissionGuard>
            </div>
            <Text type="secondary" style={{ fontSize: 11 }}>
              approveRejectReturn: {can("approveRejectReturn") ? "✅" : "❌"}
            </Text>
          </Col>
          <Col span={8}>
            <Text strong>Button</Text>
            <div style={{ marginTop: 4 }}>
              <PermissionGuard action="viewExportGraph" mode="disabled">
                <Button type="primary">ส่งออกรายงาน</Button>
              </PermissionGuard>
            </div>
            <Text type="secondary" style={{ fontSize: 11 }}>
              viewExportGraph: {can("viewExportGraph") ? "✅" : "❌"}
            </Text>
          </Col>
        </Row>
      </Card>

      {/* ============================================ */}
      {/* EXAMPLE 3: Fallback */}
      {/* ============================================ */}
      <Card style={{ marginTop: 16 }}>
        <Title level={5}>
          <SafetyOutlined style={{ marginRight: 8 }} />
          รูปแบบที่ 3: Fallback content (mode="fallback")
        </Title>
        <Text type="secondary">
          แสดงข้อความแจ้งเตือนเมื่อไม่มีสิทธิ์ แทนการซ่อนเฉยๆ
        </Text>

        <Divider />

        <Row gutter={16}>
          <Col span={12}>
            <PermissionGuard
              action="auditLog"
              mode="fallback"
              fallback={
                <Alert
                  message="ไม่มีสิทธิ์ดู Audit Log"
                  description="เฉพาะ Admin, Checker และ Auditor เท่านั้นที่เข้าถึง Audit Log ได้"
                  type="warning"
                  showIcon
                />
              }
            >
              <Alert message="Audit Log Content" type="success" showIcon />
            </PermissionGuard>
          </Col>
          <Col span={12}>
            <PermissionGuard
              action="canRegisterUser"
              mode="fallback"
              fallback={
                <Button disabled style={{ opacity: 0.4 }}>
                  <PlusOutlined /> สร้างผู้ใช้ใหม่ (ไม่มีสิทธิ์)
                </Button>
              }
            >
              <Button type="primary" icon={<PlusOutlined />}>
                สร้างผู้ใช้ใหม่
              </Button>
            </PermissionGuard>
          </Col>
        </Row>
      </Card>

      {/* ============================================ */}
      {/* EXAMPLE 4: ใช้ can() โดยตรงใน Code */}
      {/* ============================================ */}
      <Card style={{ marginTop: 16 }}>
        <Title level={5}>
          <UserOutlined style={{ marginRight: 8 }} />
          รูปแบบที่ 4: ใช้ can() โดยตรงใน Logic
        </Title>
        <Text type="secondary">
          เหมาะกับกรณีที่ต้องการควบคุมหลาย element หรือ condition ที่ซับซ้อน
        </Text>

        <Divider />

        <Paragraph>
          <Text code>
            {`const { can } = usePermission();`}
            <br />
            {`if (can("approveRejectReturn")) { /* แสดงปุ่มอนุมัติ */ }`}
            <br />
            {`if (!can("dataEntry")) { /* ปิดการแก้ไข */ }`}
          </Text>
        </Paragraph>

        <Table
          dataSource={[
            {
              key: "1",
              name: "ข้อมูล A",
              action: (
                <Space>
                  <PermissionGuard action="dataEntry">
                    <Button size="small" type="link">
                      แก้ไข
                    </Button>
                  </PermissionGuard>
                  <PermissionGuard action="editDeleteData">
                    <Button size="small" type="link" danger>
                      ลบ
                    </Button>
                  </PermissionGuard>
                  <PermissionGuard action="approveRejectReturn">
                    <Button size="small" type="link" style={{ color: "#52c41a" }}>
                      อนุมัติ
                    </Button>
                  </PermissionGuard>
                </Space>
              ),
              status: "Pending",
            },
            {
              key: "2",
              name: "ข้อมูล B",
              action: (
                <Space>
                  <PermissionGuard action="dataEntry">
                    <Button size="small" type="link">
                      แก้ไข
                    </Button>
                  </PermissionGuard>
                  <PermissionGuard action="editDeleteData">
                    <Button size="small" type="link" danger>
                      ลบ
                    </Button>
                  </PermissionGuard>
                  <PermissionGuard action="approveRejectReturn">
                    <Button size="small" type="link" style={{ color: "#52c41a" }}>
                      อนุมัติ
                    </Button>
                  </PermissionGuard>
                </Space>
              ),
              status: "Completed",
            },
          ]}
          columns={[
            { title: "รายการ", dataIndex: "name", key: "name" },
            { title: "สถานะ", dataIndex: "status", key: "status" },
            {
              title: "การดำเนินการ",
              dataIndex: "action",
              key: "action",
              render: (v: React.ReactNode) => v,
            },
          ]}
          pagination={false}
          size="small"
          bordered
        />
      </Card>

      {/* ============================================ */}
      {/* SUMMARY */}
      {/* ============================================ */}
      <Card style={{ marginTop: 16 }}>
        <Title level={5}>สรุปการใช้งาน Permission ในหน้าบ้าน</Title>
        <Descriptions column={1} bordered size="small">
          <Descriptions.Item label="Hook">usePermission()</Descriptions.Item>
          <Descriptions.Item label="Component">
            {`<PermissionGuard>`}
          </Descriptions.Item>
          <Descriptions.Item label="List of permissions">
            {PERMISSION_ACTIONS.join(", ")}
          </Descriptions.Item>
          <Descriptions.Item label="API Endpoint">
            /api/v1/permissions/&#123;roleName&#125;
          </Descriptions.Item>
          <Descriptions.Item label="วิธีการทำงาน">
            JWT (role) → API fetch permissions → can() / PermissionGuard
          </Descriptions.Item>
        </Descriptions>
      </Card>
    </div>
  );
}
