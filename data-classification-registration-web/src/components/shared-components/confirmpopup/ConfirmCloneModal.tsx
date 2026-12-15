import React, { useState, useEffect } from 'react';
import { Modal, Button, Typography, Space, Select, Spin } from 'antd';
import { CopyOutlined } from '@ant-design/icons'; // 1. นำเข้า Icon จาก Ant Design
import { MiddleApi } from '@/services/middle.service';

interface ConfirmCloneModalProps {
  open: boolean;
  onConfirm: (targetYear: number | string) => void;
  onCancel: () => void;
  isLoading?: boolean;
  sourceYear?: string | number;
  targetYear?: number | string;
}

const ConfirmCloneModal: React.FC<ConfirmCloneModalProps> = ({
  open,
  onConfirm,
  onCancel,
  isLoading = false,
  sourceYear = '2026',
  targetYear
}) => {
  const [selectedYear, setSelectedYear] = useState<number | string | null>(null);
  const [yearOptions, setYearOptions] = useState<{ label: string; value: number | string }[]>([]);
  const [fetchingYears, setFetchingYears] = useState<boolean>(false);

  useEffect(() => {
    const fetchYears = async () => {
      if (!open) return;

      setFetchingYears(true);
      try {
        const res = await MiddleApi('/api/Master/years', { method: 'GET' });

        let yearsList: any[] = [];
        if (Array.isArray(res)) {
          yearsList = res;
        } else if (res?.data && Array.isArray(res.data)) {
          yearsList = res.data;
        }

        const formattedOptions = yearsList.map((item: any) => {
          const yearVal = typeof item === 'object' ? (item.year || item.value) : item;
          return {
            label: String(yearVal),
            value: yearVal
          };
        });

        setYearOptions(formattedOptions);
      } catch (error) {
        console.error("เกิดข้อผิดพลาดในการโหลดรายการปี:", error);
      } finally {
        setFetchingYears(false);
      }
    };

    fetchYears();
  }, [open]);

  // Reset ค่าเมื่อปิด Modal
  useEffect(() => {
    if (!open) {
      setSelectedYear(null);
    }
  }, [open]);

  const handleConfirm = () => {
    if (selectedYear) {
      onConfirm(selectedYear);
    }
  };

  return (
    <Modal
      open={open}
      footer={null}
      closable={false}
      centered
      width={480}
      style={{ maxWidth: 'calc(100vw - 32px)', margin: '0 auto' }}
      styles={{
        body: {
          textAlign: 'center',
          padding: '32px 24px',
        }
      }}
    >
      <div style={{ marginBottom: 16 }}>
        {/* 2. แทนที่ SVG เดิมด้วย Icon ของ Ant Design */}
        <CopyOutlined style={{ fontSize: '64px', color: '#EAA13A' }} />
      </div>

      <Typography.Title
        level={4}
        style={{
          color: '#003399',
          marginTop: 0,
          marginBottom: 12,
          fontWeight: 700,
          fontSize: '20px'
        }}
      >
        ต้องการทำสำเนาข้อมูลเอกสารใช่หรือไม่ ?
      </Typography.Title>

      <Typography.Text
        type="secondary"
        style={{
          display: 'block',
          marginBottom: 20,
          fontSize: '15px',
          color: '#555555'
        }}
      >
        ระบบจะทำสำเนาข้อมูลเอกสารจากปีปัจจุบัน ({sourceYear}) ไปยังปีที่ระบุด้านล่าง
      </Typography.Text>

      <div style={{ marginBottom: 28 }}>
        <Typography.Text
          style={{
            display: 'block',
            marginBottom: 8,
            fontSize: '14px',
            color: '#333333',
            fontWeight: 500
          }}
        >
          ปีที่ต้องการทำสำเนาไป
        </Typography.Text>
        <Select
          placeholder="โปรดระบุ"
          value={selectedYear}
          onChange={(val) => setSelectedYear(val)}
          loading={fetchingYears}
          style={{ width: 220, height: 40 }}
          notFoundContent={fetchingYears ? <Spin size="small" /> : 'ไม่พบข้อมูลปี'}
          options={yearOptions}
        />
      </div>

      {/* Action Buttons */}
      <Space
        size="middle"
        style={{
          display: 'flex',
          justifyContent: 'center',
          gap: '16px'
        }}
      >
        <Button
          onClick={onCancel}
          disabled={isLoading}
          style={{
            width: 120,
            height: 40,
            borderRadius: 8,
            borderColor: '#003399',
            color: '#003399',
            fontWeight: 500,
            fontSize: '15px'
          }}
        >
          ยกเลิก
        </Button>
        <Button
          type="primary"
          onClick={handleConfirm}
          loading={isLoading}
          disabled={!selectedYear}
          style={{
            width: 120,
            height: 40,
            borderRadius: 8,
            backgroundColor: '#003399',
            fontWeight: 500,
            fontSize: '15px'
          }}
        >
          ยืนยัน
        </Button>
      </Space>
    </Modal>
  );
};

export default ConfirmCloneModal;