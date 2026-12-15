"use client";

import { LockOutlined, UserOutlined } from "@ant-design/icons";
import { Alert, Button, Card, Form, Input, message, Typography } from "antd";
import { useState } from "react";
import { forgotPasswordExternal } from "@/services/auth2.service";

const { Title, Text } = Typography;

export default function ForgotPasswordPage() {
  const [loading, setLoading] = useState(false);
  const [done, setDone] = useState(false);
  const [successMsg, setSuccessMsg] = useState("");

  const onFinish = async (values: {
    username: string;
    newPassword: string;
  }) => {
    setLoading(true);
    try {
      const result = await forgotPasswordExternal(
        values.username,
        values.newPassword,
      );
      setSuccessMsg(result.message || "เปลี่ยนรหัสผ่านเรียบร้อยแล้ว");
      setDone(true);
    } catch (err: unknown) {
      const e = err as Record<string, unknown>;
      const msg =
        (e as { message?: string })?.message ||
        "ไม่สามารถเปลี่ยนรหัสผ่านได้ กรุณาลองอีกครั้ง";
      message.error(msg);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="h-screen flex items-center justify-center bg-gray-50">
      <Card style={{ width: 420, borderRadius: 12 }} className="shadow-md">
        <div className="text-center mb-6">
          <Title level={3} className="!mb-1">
            รีเซ็ตรหัสผ่าน
          </Title>
          <Text type="secondary">
            กรอกชื่อผู้ใช้และรหัสผ่านใหม่เพื่อตั้งรหัสผ่านใหม่โดยตรง
          </Text>
        </div>

        {done ? (
          <div className="text-center">
            <div
              style={{
                fontSize: 48,
                color: "#52c41a",
                marginBottom: 16,
              }}
            >
              ✓
            </div>
            <Title level={4}>เปลี่ยนรหัสผ่านเรียบร้อย</Title>
            <Alert
              type="success"
              showIcon
              title={successMsg}
              style={{ textAlign: "left", marginBottom: 16 }}
            />
            <div>
              <Button type="link" href="/auth2/login">
                กลับไปหน้าเข้าสู่ระบบ
              </Button>
            </div>
          </div>
        ) : (
          <Form
            name="forgot-password"
            onFinish={onFinish}
            layout="vertical"
            size="large"
          >
            <Form.Item
              name="username"
              rules={[{ required: true, message: "กรุณากรอกชื่อผู้ใช้" }]}
            >
              <Input
                prefix={<UserOutlined className="text-gray-400" />}
                placeholder="ชื่อผู้ใช้"
              />
            </Form.Item>

            <Form.Item
              name="newPassword"
              rules={[
                { required: true, message: "กรุณากรอกรหัสผ่านใหม่" },
                { min: 8, message: "รหัสผ่านต้องมีอย่างน้อย 8 ตัวอักษร" },
              ]}
            >
              <Input.Password
                prefix={<LockOutlined className="text-gray-400" />}
                placeholder="รหัสผ่านใหม่"
              />
            </Form.Item>

            <Form.Item className="!mb-0">
              <Button type="primary" htmlType="submit" loading={loading} block>
                เปลี่ยนรหัสผ่าน
              </Button>
            </Form.Item>
          </Form>
        )}

        <div className="text-center mt-4">
          <Button type="link" href="/auth2/login">
            กลับไปหน้าเข้าสู่ระบบ
          </Button>
        </div>
      </Card>
    </div>
  );
}
