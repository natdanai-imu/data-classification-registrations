"use client";

import { LockOutlined, UserOutlined } from "@ant-design/icons";
import { Button, Card, Form, Input, Typography, message } from "antd";
import Image from "next/image";
import { useRouter } from "next/navigation";
import { env } from "next-runtime-env";
import { useState } from "react";
import { useAuth2 } from "@/config/Auth2Context";

const { Title, Text } = Typography;

export default function LoginExternal() {
  const { login } = useAuth2();
  const router = useRouter();
  const [loading, setLoading] = useState(false);

  const onFinish = async (values: { username: string; password: string }) => {
    setLoading(true);
    try {
      await login({ username: values.username, password: values.password });
      router.replace("/applications/home");
    } catch (err: unknown) {
      const e = err as Record<string, unknown>;
      const errorBody = e?.error as Record<string, unknown> | undefined;
      const msg =
        (errorBody?.body as Record<string, unknown> | undefined)?.message as string ||
        (errorBody?.message as string) ||
        (errorBody?.detail as string) ||
        (e as { message?: string })?.message ||
        "เข้าสู่ระบบไม่สำเร็จ กรุณาลองอีกครั้ง";
      // ใช้ antd message หรือ alert ก็ได้
      message.error(msg);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="h-screen flex items-center justify-center bg-gray-50">
      <Card style={{ width: 420, borderRadius: 12 }} className="shadow-md">
        <div className="text-center mb-6">
          {/* Logo */}
          {env("NEXT_PUBLIC_LOGOBANK") && (
            <Image
              src={env("NEXT_PUBLIC_LOGOBANK") ?? ""}
              alt="Logo"
              width={160}
              height={45}
              className="mx-auto mb-4"
              style={{ objectFit: "contain" }}
            />
          )}

          <Title level={3} className="!mb-1">
            {env("NEXT_PUBLIC_APPNAME")}
          </Title>
          <Text type="secondary">สำหรับผู้ใช้งานภายนอก</Text>
        </div>

        <Form
          name="auth2-login"
          onFinish={onFinish}
          layout="vertical"
          size="large"
          autoComplete="off"
        >
          <Form.Item
            name="username"
            rules={[{ required: true, message: "กรุณากรอก Username" }]}
          >
            <Input
              prefix={<UserOutlined className="text-gray-400" />}
              placeholder="Username"
            />
          </Form.Item>

          <Form.Item
            name="password"
            rules={[{ required: true, message: "กรุณากรอก Password" }]}
          >
            <Input.Password
              prefix={<LockOutlined className="text-gray-400" />}
              placeholder="Password"
            />
          </Form.Item>

          <Form.Item className="!mb-0">
            <Button type="primary" htmlType="submit" loading={loading} block>
              Sign In
            </Button>
          </Form.Item>
        </Form>

        <div className="text-center mt-2">
          <Button type="link" href="/auth2/forgot-password" style={{ fontSize: 13 }}>
            ลืมรหัสผ่าน?
          </Button>
        </div>

        <div className="text-right mt-4">
          <Text type="secondary" style={{ fontSize: 12 }}>
            VERSION:{" "}
            {env("NEXT_PUBLIC_ENVNAME") !== "prod" && (
              <Text type="warning" style={{ fontSize: 12 }}>
                [ {env("NEXT_PUBLIC_ENVNAME")} ]{" "}
              </Text>
            )}
            {env("NEXT_PUBLIC_APPVERSION")}
          </Text>
        </div>
      </Card>
    </div>
  );
}
