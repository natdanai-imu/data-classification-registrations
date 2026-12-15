import React from 'react';
import { Modal, Button, Typography, Space } from 'antd';
import {UploadOutlined } from '@ant-design/icons';

interface ConfirmUploadPopupProps {
    open: boolean;
    onConfirm: () => void;
    onCancel: () => void;
    isLoading?: boolean;
}

const ConfirmUploadPopup: React.FC<ConfirmUploadPopupProps> = ({
    open,
    onConfirm,
    onCancel,
    isLoading = false,
}) => {
    return (
        <Modal
            open={open}
            footer={null}
            closable={false}
            centered
            width={500}
            styles={{
                body: {
                    textAlign: 'center',
                    padding: '40px 32px',
                }
            }}
        >
            <div style={{ marginBottom: 24, display: 'flex', justifyContent: 'center' }}>
  <UploadOutlined 
    style={{ 
      fontSize: '48px', 
      color: '#003399', 
      backgroundColor: '#f0f5ff', 
      padding: '16px', 
      borderRadius: '50%' 
    }} 
  />
</div>

            <Typography.Title
                level={4}
                style={{
                    color: '#003399',
                    marginTop: 0,
                    marginBottom: 12,
                    fontWeight: 600,
                    fontSize: '20px'
                }}
            >
                ยืนยันการอัปโหลดหลักฐานการทำลายใช่หรือไม่ ?
            </Typography.Title>

            <Typography.Text
                style={{
                    display: 'block',
                    marginBottom: 36,
                    fontSize: '15px',
                    color: '#444444'
                }}
            >
                ระบบจะบันทึกหลักฐานการทำลายเอกสารที่คุณอัปโหลด เข้าสู่ระบบทันที
            </Typography.Text>

            <Space
                size="middle"
                style={{
                    display: 'flex',
                    justifyContent: 'center',
                    gap: '24px'
                }}
            >
                <Button
                    onClick={onCancel}
                    disabled={isLoading}
                    style={{
                        width: 140,
                        height: 44,
                        borderRadius: 8,
                        borderColor: '#003399',
                        color: '#003399',
                        fontWeight: 500,
                        fontSize: '16px'
                    }}
                >
                    ยกเลิก
                </Button>
                <Button
                    type="primary"
                    onClick={onConfirm}
                    loading={isLoading}
                    style={{
                        width: 140,
                        height: 44,
                        borderRadius: 8,
                        backgroundColor: '#003399',
                        fontWeight: 500,
                        fontSize: '16px'
                    }}
                >
                    ยืนยัน
                </Button>
            </Space>
        </Modal>
    );
};

export default ConfirmUploadPopup;