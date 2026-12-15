'use client';
import { Button, Card, Col, Row, Typography, Upload, message } from 'antd';
import { ArrowLeftOutlined, FileTextOutlined, DownloadOutlined } from '@ant-design/icons';
import Link from 'next/link';
import { useState } from 'react';
import { MiddleApi } from '@/services/middle.service';
import type { UploadProps } from 'antd';
import { useAuth2 } from '@/config/Auth2Context';

export default function BulkImport() {
  const [selectedFileName, setSelectedFileName] = useState<string>('No file chosen');
  const [hasFile, setHasFile] = useState<boolean>(false);
  const [rawFileObject, setRawFileObject] = useState<File | null>(null);

  const [downloading, setDownloading] = useState<boolean>(false);
  const [importing, setImporting] = useState<boolean>(false);

  const { username, user } = useAuth2();

  // ปรับแต่ง UploadProps ให้รองรับ TypeScript และสกัดเอา Raw File มาใช้ให้ถูกต้อง
  const uploadProps: UploadProps = {
    multiple: false,
    showUploadList: false,
    accept: '.xlsx',
    beforeUpload(file) {
      const actualFile = (file as any).originFileObj || file;

      setSelectedFileName(actualFile.name);
      setHasFile(true);
      setRawFileObject(actualFile);

      message.success(`เลือกไฟล์ ${actualFile.name} เรียบร้อยแล้ว`);
      return false;
    }
  };

  const handleImportSubmit = async () => {
    if (!hasFile || !rawFileObject) return;

    setImporting(true);

    const formData = new FormData();
    formData.append('file', rawFileObject);

    // 3. 🌟 แนบฟิลด์ 'owner' เข้าไปด้วยในรูปแบบ string (ดึงจากผู้ใช้ที่ล็อกอินจริง)
    const currentOwner = username || user?.username || user?.name || "Unknown";
    formData.append('owner', currentOwner);

    try {
      const response = await fetch('http://localhost:5242/api/Registration/excel-import', 
        {
        method: 'POST',
        body: formData,
      });

      if (!response.ok) {
        let errorDetail = '';
        try {
          const errorJson = await response.json();
          // พยายามดึงโครงสร้าง Validation Error ออกมาแสดงให้ละเอียดที่สุด
          if (typeof errorJson === 'string') {
            errorDetail = errorJson;
          } else {
            // โครงสร้างจาก Next proxy: { success:false, error:{ status, statusText, url, body:{ status, message } } }
            errorDetail =
              errorJson?.error?.body?.message ||
              errorJson?.message ||
              errorJson?.error?.message ||
              (typeof errorJson?.error === 'string' ? errorJson.error : '') ||
              JSON.stringify(errorJson.errors || errorJson);
          }
        } catch {
          errorDetail = await response.text();
        }
        // แปลงเป็น string เสมอ (ป้องกัน [object Object])
        throw new Error(`Server error (${response.status}): ${String(errorDetail)}`);
      }

      const res = await response.json();
      message.success('นำเข้าข้อมูลสำเร็จเรียบร้อยแล้ว');

      setHasFile(false);
      setSelectedFileName('No file chosen');
      setRawFileObject(null);
    } catch (error: any) {
      console.error("Excel Import Error Detail:", error);
      message.error(error.message || 'นำเข้าข้อมูลไม่สำเร็จ');
    } finally {
      setImporting(false);
    }
  };

  const handleDownloadTemplate = async () => {
    setDownloading(true);
    try {
      const apiUrl = '/api/Registration/template-excel-download';
      const link = document.createElement('a');
      link.href = apiUrl;
      link.setAttribute('download', 'template-classification.xlsx');
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      message.success('เริ่มดาวน์โหลดตัวอย่างตารางแล้ว');
    } catch (error) {
      console.error("Download Template Error:", error);
      message.error('ดาวน์โหลดตัวอย่างตารางไม่สำเร็จ');
    } finally {
      setDownloading(false);
    }
  };

  return (
    <div style={{ backgroundColor: '#F4F6F9', minHeight: '100vh', padding: '24px', fontFamily: 'sans-serif', position: 'relative' }}>

      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px', padding: '0 8px' }}>
        <div>
          <Link href="/applications/classification" style={{ display: 'flex', alignItems: 'center', gap: '8px', color: '#003399', fontSize: '16px', fontWeight: 600, textDecoration: 'none' }}>
            <ArrowLeftOutlined style={{ fontSize: '16px' }} />
            ออกจากหน้านี้
          </Link>
        </div>

        <div>
          <Button
            type="default"
            icon={<DownloadOutlined />}
            loading={downloading}
            onClick={handleDownloadTemplate}
            style={{
              borderRadius: '6px',
              color: '#003399',
              borderColor: '#003399',
              fontWeight: 500,
              height: '38px'
            }}
          >
            ดาวน์โหลดตัวอย่างตาราง
          </Button>
        </div>
      </div>

      <div style={{ marginTop: '12px', marginBottom: '40px', textAlign: 'center' }}>
        <Typography.Title level={3} style={{ margin: 0, color: '#444', fontWeight: 600, fontSize: '24px' }}>
          นำเข้าข้อมูล
        </Typography.Title>
      </div>

      <Row justify="center" align="middle" style={{ minHeight: '50vh' }}>
        <Col xs={24} sm={20} md={14} lg={10} xl={9}>
          <Card
            variant="borderless"
            style={{
              borderRadius: 16,
              boxShadow: '0 4px 20px rgba(0, 0, 0, 0.04)',
              padding: '40px 32px',
              backgroundColor: '#fff'
            }}
          >
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', textAlign: 'center' }}>

              <div style={{ display: 'flex', alignItems: 'center', gap: '16px', width: '100%', marginBottom: '32px', paddingLeft: '16px' }}>
                <FileTextOutlined style={{ fontSize: '44px', color: '#3b82f6', marginTop: '4px' }} />

                <div style={{ textAlign: 'left' }}>
                  <Typography.Title level={4} style={{ margin: '0 0 6px 0', fontSize: '22px', fontWeight: 700, color: '#222' }}>
                    นำเข้า Data Classification
                  </Typography.Title>
                  <Typography.Text type="secondary" style={{ fontSize: '14px', color: '#888' }}>
                    ไฟล์ Excel (.xlsx)
                  </Typography.Text>
                </div>
              </div>

              <div style={{ width: '100%', display: 'flex', alignItems: 'center', justifyContent: 'center', gap: '16px', marginBottom: '48px' }}>
                <Upload {...uploadProps}>
                  <Button
                    style={{
                      backgroundColor: '#efefef',
                      border: 'none',
                      borderRadius: '6px',
                      height: '38px',
                      padding: '0 16px',
                      color: '#444',
                      fontSize: '14px'
                    }}
                  >
                    Choose File
                  </Button>
                </Upload>
                <span style={{ color: hasFile ? '#333' : '#999', fontSize: '14px', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', maxWidth: '240px' }}>
                  {selectedFileName}
                </span>
              </div>

              <div style={{ width: '100%', padding: '0 12px' }}>
                <Button
                  type="primary"
                  block
                  disabled={!hasFile}
                  loading={importing}
                  icon={!importing && <DownloadOutlined style={{ fontSize: '16px' }} />}
                  onClick={handleImportSubmit}
                  style={{
                    height: '46px',
                    borderRadius: '8px',
                    backgroundColor: hasFile ? '#003399' : '#cccccc',
                    borderColor: hasFile ? '#003399' : '#cccccc',
                    color: hasFile ? '#ffffff' : '#999999',
                    fontSize: '16px',
                    fontWeight: 500,
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    gap: '8px',
                    boxShadow: 'none'
                  }}
                >
                  {importing ? 'กำลังนำเข้าข้อมูล...' : 'นำเข้า'}
                </Button>
              </div>

            </div>
          </Card>
        </Col>
      </Row>

    </div>
  );
}