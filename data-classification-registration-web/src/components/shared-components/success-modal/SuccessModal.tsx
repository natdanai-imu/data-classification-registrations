"use client";
import React from 'react';
import { CheckCircleFilled } from '@ant-design/icons';

interface SuccessModalProps {
  visible: boolean;
  title?: string;
  subTitle?: string;
}

export default function SuccessModal({ visible, title = "บันทึกข้อมูลสำเร็จ", subTitle = "ระบบกำลังพาท่านกลับสู่หน้าหลัก..." }: SuccessModalProps) {
  if (!visible) return null;

  return (
    <div style={{
      position: 'fixed', top: 0, left: 0, right: 0, bottom: 0,
      backgroundColor: 'rgba(0, 0, 0, 0.45)', display: 'flex',
      alignItems: 'center', justifyContent: 'center', zIndex: 1000,
      fontFamily: 'sans-serif'
    }}>
      <div style={{
        backgroundColor: '#fff', padding: '40px', borderRadius: '12px',
        textAlign: 'center', boxShadow: '0 4px 12px rgba(0,0,0,0.15)',
        maxWidth: '400px', width: '90%'
      }}>
        <CheckCircleFilled style={{ fontSize: '56px', color: '#52c41a', marginBottom: '16px' }} />
        <h3 style={{ margin: '0 0 8px 0', fontSize: '20px', color: '#222', fontWeight: 600 }}>{title}</h3>
        <p style={{ margin: 0, fontSize: '14px', color: '#666' }}>{subTitle}</p>
      </div>
    </div>
  );
}