"use client";
import React, { useEffect, useState } from 'react';
import { Button, Card, Col, Row, Typography, Skeleton, message, Modal, Tooltip } from 'antd';
import { ArrowLeftOutlined, ExclamationCircleOutlined, CalendarOutlined } from '@ant-design/icons';
import { MiddleApi } from '@/services/middle.service';
import { useRouter } from 'next/navigation';
import ActionButtonsGroup from '@/components/shared-components/ActionButtonsGroup';

interface ViewDetailProps {
  dataId: string;
  initialData?: any;
  onBack: () => void;
  onDelete?: (id: string) => void;
  onEditClick: () => void;
  onGoToApproval?: () => void;
  displaySequence?: number | string;
}

export default function ViewDetail({
  dataId,
  initialData,
  onBack,
  onDelete,
  onEditClick,
  onGoToApproval,
  displaySequence
}: ViewDetailProps) {
  const [loading, setLoading] = useState<boolean>(false);
  const [data, setData] = useState<any | null>(null);
  const router = useRouter();

  useEffect(() => {
    const fetchDetailFromDb = async () => {
      setLoading(true);
      try {
        console.log(`📡 กำลังยิง API ดึงข้อมูล Full Detail สำหรับ ID: ${dataId}`);
        const res = await MiddleApi(`/api/Registration/${dataId}`, {
          method: 'GET'
        });

        console.log("Raw Response (ข้อมูลดิบจาก API):", res);

        if (res) {
          const actualData = res?.data?.data || res?.data || res?.result || res;
          console.log("ข้อมูลที่แกะแล้วและพร้อมใช้ (actualData):", actualData);
          setData(actualData);
        } else {
          setData(null);
        }
      } catch (error) {
        console.error("ล้มเหลวในการโหลดข้อมูลรายละเอียด:", error);
        message.error("ไม่สามารถเชื่อมต่อเซิร์ฟเวอร์เพื่อโหลดข้อมูลได้");
      } finally {
        setLoading(false);
      }
    };

    if (dataId) {
      fetchDetailFromDb();
    } else if (initialData) {
      console.log("ไม่มี dataId จึงใช้ข้อมูลจาก initialData แทน");
      setData(initialData);
    }
  }, [dataId]);

  const formatDate = (dateValue: any) => {
    if (!dateValue) return "-";

    let rawDate = dateValue;
    if (typeof dateValue === 'object' && dateValue?.$date) {
      rawDate = dateValue.$date;
    }

    const d = new Date(rawDate);
    if (isNaN(d.getTime())) return "-";

    const day = String(d.getDate()).padStart(2, '0');
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const year = d.getFullYear()

    return `${day}/${month}/${year}`;
  };

  const handleEdit = () => {
    console.log(`ย้ายจากหน้าพรีวิวไปสู่โหมดฟอร์มแก้ไขไอดี: ${dataId}`);
    onEditClick();
  };

  const handleDelete = () => {
    Modal.confirm({
      title: 'ยืนยันการลบข้อมูลนี้?',
      icon: <ExclamationCircleOutlined />,
      content: 'คุณแน่ใจหรือไม่ว่าต้องการลบทะเบียนข้อมูลชิ้นนี้ออกจากระบบฐานข้อมูลอย่างถาวร?',
      okText: 'ยืนยันลบ',
      okType: 'danger',
      cancelText: 'ยกเลิก',
      onOk: async () => {
        try {
          const apiUrl = `/api/Registration/DeleteDataClassById/${dataId}`;
          console.log(`ส่งคำขอลบไปที่: [POST] ${apiUrl}`);
          const res = await MiddleApi(apiUrl, {
            method: 'POST'
          });

          if (res && (res.status === 400 || res.status === 405 || res.errors)) {
            throw new Error(res.title || "เซิร์ฟเวอร์ปฏิเสธการลบข้อมูล");
          }

          message.success('ลบข้อมูลออกจากฐานข้อมูลสำเร็จเรียบร้อย');
          if (onDelete) onDelete(dataId);
          onBack();
          return;
        } catch (error: any) {
          console.error("บล็อกจับ Error หน้า ViewDetail ทำงาน:", error);
          message.error(error?.message || "เซิร์ฟเวอร์ปฏิเสธการลบข้อมูล หรือ HTTP Method ไม่ถูกต้อง");
        }
      }
    });
  };

  const handleButtonClick = (buttonKey: string) => {
    switch (buttonKey) {
      case 'edit':
        handleEdit();
        break;
      case 'delete':
        handleDelete();
        break;
      case 'view_approval':
        if (onGoToApproval) {
          onGoToApproval();
        } else {
          router.push(`/applications/classification/approval?id=${dataId}&seq=${displaySequence || ''}`);
        }
        break;
      default:
        break;
    }
  };

  const renderField = (label: string, value: any, isDate: boolean = false) => {
    const displayValue = (value !== null && value !== undefined && value !== "") ? String(value) : "-";

    return (
      <div style={{ width: '100%' }}>
        <Typography.Text style={{ display: 'block', marginBottom: '6px', fontSize: '14px', color: '#4A5568', fontWeight: 500 }}>
          {label}
        </Typography.Text>
        <div style={{
          width: '100%',
          height: '42px', 
          padding: '0 14px',
          borderRadius: '8px',
          border: '1px solid #E2E8F0',
          backgroundColor: '#EFEFEF',
          color: '#2D3748',
          boxSizing: 'border-box',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          fontSize: '14px',
          overflow: 'hidden'
        }}>
          <Tooltip title={displayValue !== "-" ? displayValue : ""}>
            <span style={{
              whiteSpace: 'nowrap',
              overflow: 'hidden',
              textOverflow: 'ellipsis',
              flex: 1,
              marginRight: isDate ? '8px' : '0'
            }}>
              {displayValue}
            </span>
          </Tooltip>
          {isDate && <CalendarOutlined style={{ color: '#718096', fontSize: '16px', flexShrink: 0 }} />}
        </div>
      </div>
    );
  };

  return (
    <div style={{ backgroundColor: '#f4f6f9', minHeight: '100vh', padding: '40px 20px', fontFamily: 'sans-serif' }}>

      <div style={{ display: 'flex', gap: '16px', marginBottom: '24px', flexDirection: 'column' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', position: 'relative', width: '100%', minHeight: '40px' }}>
          <Button
            type="text"
            icon={<ArrowLeftOutlined />}
            onClick={onBack}
            style={{ color: '#003399', fontSize: '16px', fontWeight: 600, padding: 0, display: 'flex', alignItems: 'center', gap: '4px' }}
          >
            ออกจากหน้านี้
          </Button>

          <div style={{ position: 'absolute', left: '50%', transform: 'translateX(-50%)' }}>
            <Typography.Title level={3} style={{ margin: 0, color: '#333', fontWeight: 600, fontSize: '24px' }}>
              รายละเอียดข้อมูลทะเบียน
            </Typography.Title>
          </div>
          <div style={{ width: '96px' }} />
        </div>

        <div style={{ display: 'flex', justifyContent: 'flex-end', width: '100%' }}>
          <Button
            style={{
              backgroundColor: '#0033aa',
              color: '#ffffff',
              borderRadius: '6px',
              height: '40px',
              padding: '0 16px',
              fontWeight: 500,
              border: 'none'
            }}
          >
            ส่งออกไฟล์
          </Button>
        </div>
      </div>

      <Card
        style={{ borderRadius: 12, boxShadow: '0 4px 16px rgba(0,0,0,0.02)', padding: '24px 32px', maxWidth: '1200px', margin: '0 auto', backgroundColor: '#fff' }}
      >
        {loading ? (
          <Skeleton active paragraph={{ rows: 12 }} />
        ) : data ? (
          <div style={{ borderRadius: '8px', padding: '16px', backgroundColor: '#ffffff' }}>

            <div style={{
              borderBottom: '1px solid #E2E8F0',
              paddingBottom: '16px',
              marginBottom: '28px'
            }}>
              <Typography.Title level={4} style={{ color: '#003399', margin: 0, fontWeight: 700 ,marginBottom: '8px'}}>
                ทะเบียนข้อมูล
              </Typography.Title>
              <Typography.Text type="secondary" style={{ fontSize: '13px' }}>
                อัปเดตล่าสุดวันที่ : {formatDate(data?.updatedAt || data?.updateAt)}
              </Typography.Text>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: '20px' }}>
              <Row gutter={32}>
                <Col span={12}>
                  {renderField("เจ้าของเอกสาร", data?.makerName)}
                </Col>
                <Col span={12}>
                  {renderField("หน่วยงาน", data?.department || data?.departMent || data?.sourceFrom || data?.associatedOwnerDept)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("ชื่อเอกสารข้อมูล", data?.documentName)}
                </Col>
                <Col span={12}>
                  {renderField("ประเภทเอกสาร", data?.documentType)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("ลำดับที่", displaySequence ?? data?.sequenceNumber)}
                </Col>
                <Col span={12}>
                  {renderField("วันที่เก็บข้อมูลเอกสาร", formatDate(data?.documentDate), true)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("รหัส ROPA", data?.ropaId || data?.ropaID)}
                </Col>
                <Col span={12}>
                  {renderField("รหัสทะเบียนข้อมูล", data?.makerCode)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("วิธีการทำลายข้อมูล (Electronic)", data?.destructionMethodElectronic)}
                </Col>
                <Col span={12}>
                  {renderField("วันที่ทำลาย (Electronic)", formatDate(data?.destrucdateElec), true)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("วิธีการทำลายข้อมูล (Hard copy)", data?.destructionMethodHardCopy)}
                </Col>
                <Col span={12}>
                  {renderField("วันที่ทำลาย (Hard Copy)", formatDate(data?.destrucdateHard), true)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("ชื่อผู้ดำเนินการ", data?.makerName)}
                </Col>
                <Col span={12}>
                  {renderField("ชื่อผู้ตรวจสอบ", data?.checkerName || data?.verifiedBy)}
                </Col>
              </Row>

              <Row gutter={32}>
                <Col span={12}>
                  {renderField("ชื่อหัวหน้าหน่วยงาน", data?.approverName || data?.buHeadName || data?.approvedBy)}
                </Col>
                <Col span={12}>
                  {renderField("หมายเหตุ", data?.remark || data?.reMark || "")}
                </Col>
                <Col />
              </Row>

              <Row justify="end" style={{ marginTop: '24px' }}>
                <ActionButtonsGroup
                  status={data?.validateStatus}
                  onActionClick={handleButtonClick}
                />
              </Row>

            </div>
          </div>
        ) : (
          <div style={{ textAlign: 'center', padding: '24px', color: '#999' }}>
            ไม่พบข้อมูลรหัสเอกสารนี้ในระบบฐานข้อมูล
          </div>
        )}
      </Card>
    </div>
  );
}