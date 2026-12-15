import { Modal, Input, Form } from "antd";
import { useEffect } from "react";

const { TextArea } = Input;

type ConfirmWithReasonProps = {
    open: boolean;
    title?: string;
    okText?: string;
    cancelText?: string;
    onConfirm: (reason: string) => void;
    onCancel: () => void;
};

const ConfirmWithReason = ({
    open,
    title = "ยืนยันการทำรายการ",
    okText = "ยืนยัน",
    cancelText = "ยกเลิก",
    onConfirm,
    onCancel,
}: ConfirmWithReasonProps) => {
    const [form] = Form.useForm();

    useEffect(() => {
        if (!open) {
            form.resetFields();
        }
    }, [open, form]);

    const handleOk = async () => {
        try {
            const values = await form.validateFields();
            onConfirm(values.reason);
        } catch {
        }
    };

    return (
        <Modal
            open={open}
            title={title}
            okText={okText}
            cancelText={cancelText}
            onOk={handleOk}
            onCancel={onCancel}
            destroyOnHidden
        >
            <Form form={form} layout="vertical" name="rejrctReason" style={{ marginBottom: "20px" }}>
                <Form.Item
                    name="reason"
                    label="เหตุผล"
                    rules={[
                        { required: true, message: "กรุณาระบุเหตุผล" },
                    ]}
                >
                    <TextArea
                        rows={4}
                        placeholder="กรุณาระบุเหตุผล..."
                        maxLength={255}
                        showCount
                    />
                </Form.Item>
            </Form>
        </Modal>
    );
};

export default ConfirmWithReason;
