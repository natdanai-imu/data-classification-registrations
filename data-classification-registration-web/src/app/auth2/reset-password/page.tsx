"use client";

import { KeyOutlined, LockOutlined } from "@ant-design/icons";
import { Button, Card, Form, Input, message, Typography } from "antd";
import { useRouter, useSearchParams } from "next/navigation";
import { Suspense, useState } from "react";
import { resetPasswordExternal } from "@/services/auth2.service";

const { Title, Text } = Typography;

function ResetPasswordForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const tokenFromUrl = searchParams.get("token") || "";
  const [loading, setLoading] = useState(false);

  const onFinish = async (values: { token: string; newPassword: string }) => {
    setLoading(true);
    try {
      await resetPasswordExternal(values.token, values.newPassword);
      message.success("รีเซ็ตรหัสผ่านสำเร็จ กรุณาเข้าสู่ระบบด้วยรหัสผ่านใหม่");
      router.replace("/auth2/login");
    } catch (err: unknown) {
      const e = err as Record<string, unknown>;
      const msg =
        (e as { message?: string })?.message ||
        "รีเซ็ตรหัสผ่านไม่สำเร็จ กรุณาลองอีกครั้ง";
      message.error(msg);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="h-screen flex items-center justify-center bg-gray-50">
      <Card style={{ width: 420, borderRadius: 12 }} className="shadow-md">
        <div className="text-center mb-6">
          <KeyOutlined
            style={{ fontSize: 40, color: "#1677ff", marginBottom: 12 }}
          />
          <Title level={3} className="!mb-1">
            รีเซ็ตรหัสผ่าน
          </Title>
          <Text type="secondary">กรอกรหัสยืนยันจากอีเมลและตั้งรหัสผ่านใหม่</Text>
        </div>

        <Form
          name="reset-password"
          onFinish={onFinish}
          layout="vertical"
          size="large"
          initialValues={{ token: tokenFromUrl }}
        >
          <Form.Item
            name="token"
            label="รหัสยืนยัน (Token)"
            rules={[{ required: true, message: "กรุณากรอกรหัสยืนยันจากอีเมล" }]}
          >
            <Input
              prefix={<KeyOutlined className="text-gray-400" />}
              placeholder="รหัสยืนยันจากอีเมล"
            />
          </Form.Item>

          <Form.Item
            name="newPassword"
            label="รหัสผ่านใหม่"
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

          <Form.Item
            name="confirmPassword"
            label="ยืนยันรหัสผ่านใหม่"
            dependencies={["newPassword"]}
            rules={[
              { required: true, message: "กรุณายืนยันรหัสผ่านใหม่" },
              ({ getFieldValue }) => ({
                validator(_, value) {
                  if (!value || getFieldValue("newPassword") === value) {
                    return Promise.resolve();
                  }
                  return Promise.reject(new Error("รหัสผ่านไม่ตรงกัน"));
                },
              }),
            ]}
          >
            <Input.Password
              prefix={<LockOutlined className="text-gray-400" />}
              placeholder="ยืนยันรหัสผ่านใหม่"
            />
          </Form.Item>

          <Form.Item className="!mb-0">
            <Button type="primary" htmlType="submit" loading={loading} block>
              รีเซ็ตรหัสผ่าน
            </Button>
          </Form.Item>
        </Form>

        <div className="text-center mt-4">
          <Button type="link" href="/auth2/login">
            กลับไปหน้าเข้าสู่ระบบ
          </Button>
        </div>
      </Card>
    </div>
  );
}

export default function ResetPasswordPage() {
  return (
    <Suspense fallback={<div>Loading...</div>}>
      <ResetPasswordForm />
    </Suspense>
  );
}
