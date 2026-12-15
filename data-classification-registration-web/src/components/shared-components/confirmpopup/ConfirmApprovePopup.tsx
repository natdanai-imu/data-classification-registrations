"use client";
import React from 'react';
import { Modal, Button, Row, Col } from 'antd';
import { CheckOutlined } from '@ant-design/icons';

interface ConfirmApprovePopupProps {
  open: boolean;
  onCancel: () => void;
  onConfirm: () => void;
  isLoading?: boolean;
  documentDetails?: {
    documentName?: string; // เปลี่ยนจาก docName เป็น documentName
    department?: string;
    makerName?: string;
  };
}

export default function ConfirmApprovePopup({
  open,
  onCancel,
  onConfirm,
  isLoading = false,
  documentDetails,
}: ConfirmApprovePopupProps) {
  return (
    <Modal
      open={open}
      onCancel={onCancel}
      footer={null}
      closable={false}
      centered
      width={500}
      styles={{ body: { padding: '32px 24px' } }} 
    >
      <div style={{ textAlign: 'center' }}>
        <div
          style={{
            backgroundColor: '#dcfce7',
            border: '4px solid #22c55e',
            width: '64px',
            height: '64px',
            borderRadius: '50%',
            display: 'inline-flex',
            alignItems: 'center',
            justifyContent: 'center',
            marginBottom: '16px',
            boxShadow: '0 4px 12px rgba(34, 197, 94, 0.2)'
          }}
        >
          <CheckOutlined style={{ color: '#22c55e', fontSize: '32px', fontWeight: 'bold' }} />
        </div>

        <h2 style={{ color: '#0047b3', fontSize: '22px', fontWeight: 'bold', margin: '0 0 8px 0' }}>
          อนุมัติข้อมูล
        </h2>
        <p style={{ color: '#555', fontSize: '15px', margin: '0 0 24px 0' }}>
          กรุณาตรวจสอบข้อมูลก่อนกดยืนยันการอนุมัติเอกสาร
        </p>

        <div
          style={{
            backgroundColor: '#f8f9fa',
            border: '1px solid #e8e8e8',
            borderRadius: '8px',
            padding: '24px',
            textAlign: 'left',
            marginBottom: '32px'
          }}
        >
          <Row gutter={[0, 12]}>
            <Col span={8} style={{ color: '#888', fontWeight: 500 }}>
              ชื่อเอกสาร:
            </Col>
            <Col span={16} style={{ color: '#333', fontWeight: 600 }}>
              {documentDetails?.documentName || 'XXXXX'} {/* เปลี่ยนเป็น documentName */}
            </Col>

            <Col span={8} style={{ color: '#888', fontWeight: 500 }}>
              หน่วยงาน:
            </Col>
            <Col span={16} style={{ color: '#333', fontWeight: 600 }}>
              {documentDetails?.department || 'XXXXX'}
            </Col>

            <Col span={8} style={{ color: '#888', fontWeight: 500 }}>
              เจ้าของเอกสาร:
            </Col>
            <Col span={16} style={{ color: '#333', fontWeight: 600 }}>
              {documentDetails?.makerName || 'XXXXX'} {/* เพิ่ม || 'XXXXX' เพื่อกันค่าว่าง */}
            </Col>
          </Row>
        </div>

        <div style={{ display: 'flex', justifyContent: 'center', gap: '16px' }}>
          <Button
            onClick={onCancel}
            disabled={isLoading}
            style={{
              width: '140px',
              height: '42px',
              borderColor: '#0047b3',
              color: '#0047b3',
              fontWeight: 600,
              borderRadius: '6px'
            }}
          >
            ยกเลิก
          </Button>
          <Button
            type="primary"
            onClick={onConfirm}
            loading={isLoading}
            style={{
              width: '140px',
              height: '42px',
              backgroundColor: '#22c55e',
              borderColor: '#22c55e',
              fontWeight: 600,
              borderRadius: '6px'
            }}
          >
            อนุมัติ
          </Button>
        </div>
      </div>
    </Modal>
  );
}