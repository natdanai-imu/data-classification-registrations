// src/components/shared-components/ConfirmSaveModal/ConfirmSaveModal.tsx
import React from 'react';
import { Modal, Button } from 'antd';
import { SaveOutlined } from '@ant-design/icons';

interface ConfirmSaveModalProps {
  open: boolean;
  onConfirm: () => void;
  onCancel: () => void;
  loading?: boolean;
}

export default function ConfirmSaveModal({ open, onConfirm, onCancel, loading = false }: ConfirmSaveModalProps) {
  return (
    <Modal
      open={open}
      onCancel={onCancel}
      footer={null}
      closable={false}
      centered
      width={480}
      style={{ padding: '40px 24px', textAlign: 'center' }}
    >
      <div style={{ textAlign: 'center' }}>
        <SaveOutlined style={{ fontSize: '56px', color: '#003399', marginBottom: '20px' }} />
        <h2 style={{ fontSize: '22px', color: '#003399', fontWeight: 600, marginBottom: '12px' }}>
          คุณต้องการบันทึกข้อมูลใช่หรือไม่ ?
        </h2>
        <p style={{ color: '#666', fontSize: '15px', marginBottom: '36px' }}>
          ระบบจะทำการบันทึกข้อมูลที่คุณสร้างขึ้นทั้งหมด
        </p>
        <div style={{ display: 'flex', justifyContent: 'center', gap: '16px' }}>
          <Button
            onClick={onCancel}
            disabled={loading}
            style={{ 
              width: '140px', 
              height: '44px', 
              borderRadius: '8px', 
              color: '#003399', 
              borderColor: '#003399', 
              fontWeight: 600, 
              fontSize: '15px' 
            }}
          >
            ยกเลิก
          </Button>
          <Button
            type="primary"
            onClick={onConfirm}
            loading={loading}
            style={{ 
              width: '140px', 
              height: '44px', 
              borderRadius: '8px', 
              backgroundColor: '#003399', 
              fontWeight: 600, 
              fontSize: '15px' 
            }}
          >
            บันทึก
          </Button>
        </div>
      </div>
    </Modal>
  );
}