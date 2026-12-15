"use client";

import { LockOutlined } from "@ant-design/icons";
import { Button, Form, Input, Modal, message } from "antd";
import { useState } from "react";
import { changePasswordExternal } from "@/services/auth2.service";

interface Props {
  open: boolean;
  onClose: () => void;
}

export default function ChangePasswordModal({ open, onClose }: Props) {
  const [loading, setLoading] = useState(false);
  const [form] = Form.useForm();

  const onFinish = async (values: {
    oldPassword: string;
    newPassword: string;
  }) => {
    setLoading(true);
    try {
      await changePasswordExternal(values.oldPassword, values.newPassword);
      message.success("เปลี่ยนรหัสผ่านสำเร็จ");
      form.resetFields();
      onClose();
    } catch (err: unknown) {
      const e = err as Record<string, unknown>;
      const errorBody = (e as { error?: Record<string, unknown> })?.error;
      const msg =
        ((errorBody?.body as Record<string, unknown> | undefined)?.message as
          | string
          | undefined) ||
        (errorBody?.message as string) ||
        (e as { message?: string })?.message ||
        "เปลี่ยนรหัสผ่านไม่สำเร็จ";
      message.error(msg);
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal
      title={
        <>
          <LockOutlined style={{ marginRight: 8 }} />
          เปลี่ยนรหัสผ่าน
        </>
      }
      open={open}
      onCancel={onClose}
      footer={null}
      destroyOnClose
    >
      <Form
        form={form}
        name="change-password"
        onFinish={onFinish}
        layout="vertical"
        size="middle"
        style={{ marginTop: 16 }}
      >
        <Form.Item
          name="oldPassword"
          label="รหัสผ่านปัจจุบัน"
          rules={[{ required: true, message: "กรุณากรอกรหัสผ่านปัจจุบัน" }]}
        >
          <Input.Password
            prefix={<LockOutlined className="text-gray-400" />}
            placeholder="รหัสผ่านปัจจุบัน"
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
            เปลี่ยนรหัสผ่าน
          </Button>
        </Form.Item>
      </Form>
    </Modal>
  );
}
