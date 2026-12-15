'use client';
import React, { useState, useEffect } from 'react';
import {Card,Row,Col,Typography,Progress,Flex,Spin,message} from 'antd';
import {EditOutlined,CheckCircleFilled,ExclamationCircleFilled,} from '@ant-design/icons';
import { MiddleApi } from '@/services/middle.service';

const { Title, Text } = Typography;

interface ProgressStats {
  completedPercent: number;
  inProgressPercent: number;
  notStartedPercent: number;
}

interface MakerData {
  totalItems: number;
  returnedItems: number;
  approvedItems: number;
  destructionDueThisMonth: number;
  classification: ProgressStats;
  destruction: ProgressStats;
}

interface CheckerData {
  pendingApproval: number;
  returnedItems: number;
  approvedItems: number;
  rejectedItems: number;
  classification: ProgressStats;
  destruction: ProgressStats;
}

interface BuHeadData {
  pendingApproval: number;
  returnedItems: number;
  approvedItems: number;
  rejectedItems: number;
  classification: ProgressStats;
  destruction: ProgressStats;
}

interface DashboardStatsResponse {
  maker?: MakerData | null;
  checker?: CheckerData | null;
  buHead?: BuHeadData | null;
}

export default function DashboardPage() {
  const [loading, setLoading] = useState<boolean>(true);
  const [messageApi, contextHolder] = message.useMessage();
  const [statsData, setStatsData] = useState<DashboardStatsResponse | null>(null);

  const fetchDashboardData = async () => {
    try {
      setLoading(true);
      const res = await MiddleApi('/api/Dashboard/stats', { method: 'GET' });
      const data: DashboardStatsResponse = res?.data || res;
      setStatsData(data);
    } catch (error) {
      console.error('Fetch Dashboard Error:', error);
      messageApi.error('ดึงข้อมูลแดชบอร์ดไม่สำเร็จ');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchDashboardData();
  }, []);

  const activeData = statsData?.maker || statsData?.checker || statsData?.buHead;

  const isMaker = !!statsData?.maker;
  const isChecker = !!statsData?.checker;

  return (
    <div style={{ backgroundColor: '#F4F6F9', minHeight: '100vh', padding: '24px 16px' }}>
      {contextHolder}

      <Row justify="space-between" align="middle" gutter={[16, 16]} style={{ marginBottom: 24 }}>
        <Col xs={24} sm={12}>
          <Typography.Title level={2} style={{ margin: 0, color: '#003399', fontWeight: 700, fontSize: '22px' }}>
            แดชบอร์ด
          </Typography.Title>
          <Typography.Text type="secondary">ภาพรวมสถานะงานและเอกสาร</Typography.Text>
        </Col>
      </Row>

      <Spin spinning={loading}>
        <Row gutter={[24, 24]} style={{ marginBottom: '24px' }}>
          <Col xs={24} md={8}>
            <Card variant="borderless" style={{ borderLeft: '5px solid #faad14', borderRadius: '12px' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <div>
                  <Text strong style={{ fontSize: '16px', color: '#434343' }}>เอกสารที่ถูกตีกลับ</Text>
                  <div style={{ fontSize: '38px', fontWeight: 'bold', color: '#d48806', margin: '8px 0', lineHeight: 1 }}>
                    {activeData?.returnedItems ?? 0}
                  </div>
                  <Text type="secondary" style={{ fontSize: '12px' }}>รอแก้ไข (MA02, MA03, CK03)</Text>
                </div>
                <EditOutlined style={{ fontSize: '24px', color: '#faad14' }} />
              </div>
            </Card>
          </Col>

          <Col xs={24} md={8}>
            <Card variant="borderless" style={{ borderLeft: '5px solid #52c41a', borderRadius: '12px' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <div>
                  <Text strong style={{ fontSize: '16px', color: '#434343' }}>ข้อมูลที่อนุมัติแล้ว </Text>
                  <div style={{ fontSize: '38px', fontWeight: 'bold', color: '#389e0d', margin: '8px 0', lineHeight: 1 }}>
                    {activeData?.approvedItems ?? 0}
                  </div>
                  <Text type="secondary" style={{ fontSize: '12px' }}>รายการสำเร็จ (BU02)</Text>
                </div>
                <CheckCircleFilled style={{ fontSize: '24px', color: '#52c41a' }} />
              </div>
            </Card>
          </Col>

          <Col xs={24} md={8}>
            <Card variant="borderless" style={{ borderLeft: '5px solid #ff4d4f', borderRadius: '12px' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <div>
                  <Text strong style={{ fontSize: '16px', color: '#434343' }}>รอบทำลายเดือนนี้ / รอดำเนินการ</Text>
                  <div style={{ fontSize: '38px', fontWeight: 'bold', color: '#cf1322', margin: '8px 0', lineHeight: 1 }}>
                    {(activeData as any)?.destructionDueThisMonth ?? (activeData as any)?.pendingApproval ?? 0}
                  </div>
                  <Text type="secondary" style={{ fontSize: '12px' }}>ใกล้ครบกำหนด / รอตรวจ</Text>
                </div>
                <ExclamationCircleFilled style={{ fontSize: '24px', color: '#ff4d4f' }} />
              </div>
            </Card>
          </Col>
        </Row>

        <Row gutter={[24, 24]} style={{ marginBottom: '24px' }}>
          <Col xs={24} md={12}>
            <Card variant="borderless" style={{ borderRadius: '16px', padding: '8px' }}>
              <div style={{ marginBottom: '20px' }}>
                <Title level={4} style={{ marginBottom: '4px', color: '#262626' }}>การจำแนกข้อมูล</Title>
                <Text type="secondary" style={{ fontSize: '12px' }}>ติดตามการจำแนกข้อมูลแยกตามสถานะ</Text>
              </div>

              <Flex vertical gap="large" style={{ width: '100%' }}>
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '8px' }}>
                    <Text type="secondary" style={{ fontSize: '12px' }}>ดำเนินการเสร็จสิ้น</Text>
                    <Text strong style={{ color: '#52c41a' }}>{activeData?.classification?.completedPercent ?? 0} %</Text>
                  </div>
                  <Progress percent={activeData?.classification?.completedPercent ?? 0} showInfo={false} strokeColor="#52c41a" size={{ height: 12 }} />
                </div>

                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '8px' }}>
                    <Text type="secondary" style={{ fontSize: '12px' }}>กำลังดำเนินการ</Text>
                    <Text strong style={{ color: '#faad14' }}>{activeData?.classification?.inProgressPercent ?? 0} %</Text>
                  </div>
                  <Progress percent={activeData?.classification?.inProgressPercent ?? 0} showInfo={false} strokeColor="#faad14" size={{ height: 12 }} />
                </div>

                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '8px' }}>
                    <Text type="secondary" style={{ fontSize: '12px' }}>ยังไม่ได้ดำเนินการ</Text>
                    <Text strong style={{ color: '#1890ff' }}>{activeData?.classification?.notStartedPercent ?? 0} %</Text>
                  </div>
                  <Progress percent={activeData?.classification?.notStartedPercent ?? 0} showInfo={false} strokeColor="#1890ff" size={{ height: 12 }} />
                </div>
              </Flex>
            </Card>
          </Col>

          <Col xs={24} md={12}>
            <Card variant="borderless" style={{ borderRadius: '16px', padding: '8px' }}>
              <div style={{ marginBottom: '20px' }}>
                <Title level={4} style={{ marginBottom: '4px', color: '#262626' }}>การทำลายข้อมูล</Title>
                <Text type="secondary" style={{ fontSize: '12px' }}>ติดตามการทำลายข้อมูล</Text>
              </div>

              <Flex vertical gap="large" style={{ width: '100%' }}>
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '8px' }}>
                    <Text type="secondary" style={{ fontSize: '12px' }}>ส่งหลักฐานทำลายสำเร็จ</Text>
                    <Text strong style={{ color: '#52c41a' }}>{activeData?.destruction?.completedPercent ?? 0} %</Text>
                  </div>
                  <Progress percent={activeData?.destruction?.completedPercent ?? 0} showInfo={false} strokeColor="#52c41a" size={{ height: 12 }} />
                </div>

                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '8px' }}>
                    <Text type="secondary" style={{ fontSize: '12px' }}>กำลังดำเนินการ</Text>
                    <Text strong style={{ color: '#faad14' }}>{activeData?.destruction?.inProgressPercent ?? 0} %</Text>
                  </div>
                  <Progress percent={activeData?.destruction?.inProgressPercent ?? 0} showInfo={false} strokeColor="#faad14" size={{ height: 12 }} />
                </div>

                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '8px' }}>
                    <Text type="secondary" style={{ fontSize: '12px' }}>ยังไม่ได้ดำเนินการ</Text>
                    <Text strong style={{ color: '#1890ff' }}>{activeData?.destruction?.notStartedPercent ?? 0} %</Text>
                  </div>
                  <Progress percent={activeData?.destruction?.notStartedPercent ?? 0} showInfo={false} strokeColor="#1890ff" size={{ height: 12 }} />
                </div>
              </Flex>
            </Card>
          </Col>
        </Row>

        <Row gutter={[16, 16]}>
          <Col xs={24} sm={12} lg={6}>
            <Card variant="borderless" style={{ borderRadius: '12px', padding: '4px 8px', boxShadow: '0 2px 8px rgba(0,0,0,0.03)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: '16px' }}>
                <Text style={{ fontSize: '15px', color: '#555', fontWeight: 500 }}>รอตรวจสอบอนุมัติ</Text>
                <div style={{ width: '12px', height: '12px', backgroundColor: '#003399', borderRadius: '3px' }}></div>
              </div>
              <div style={{ fontSize: '28px', fontWeight: 'bold', color: '#003399', lineHeight: 1 }}>
                {(activeData as any)?.pendingApproval ?? 0}
              </div>
            </Card>
          </Col>

          <Col xs={24} sm={12} lg={6}>
            <Card variant="borderless" style={{ borderRadius: '12px', padding: '4px 8px', boxShadow: '0 2px 8px rgba(0,0,0,0.03)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: '16px' }}>
                <Text style={{ fontSize: '15px', color: '#555', fontWeight: 500 }}>เอกสารทั้งหมด</Text>
                <div style={{ width: '12px', height: '12px', backgroundColor: '#10b981', borderRadius: '3px' }}></div>
              </div>
              <div style={{ fontSize: '28px', fontWeight: 'bold', color: '#003399', lineHeight: 1 }}>
                {(activeData as any)?.totalItems ?? (activeData as any)?.approvedItems ?? 0}
              </div>
            </Card>
          </Col>

          <Col xs={24} sm={12} lg={6}>
            <Card variant="borderless" style={{ borderRadius: '12px', padding: '4px 8px', boxShadow: '0 2px 8px rgba(0,0,0,0.03)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: '16px' }}>
                <Text style={{ fontSize: '15px', color: '#555', fontWeight: 500 }}>ใกล้ครบกำหนด / ปฏิเสธ</Text>
                <div style={{ width: '12px', height: '12px', backgroundColor: '#f59e0b', borderRadius: '3px' }}></div>
              </div>
              <div style={{ fontSize: '28px', fontWeight: 'bold', color: '#003399', lineHeight: 1 }}>
                {(activeData as any)?.destructionDueThisMonth ?? (activeData as any)?.rejectedItems ?? 0}
              </div>
            </Card>
          </Col>

          <Col xs={24} sm={12} lg={6}>
            <Card variant="borderless" style={{ borderRadius: '12px', padding: '4px 8px', boxShadow: '0 2px 8px rgba(0,0,0,0.03)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: '16px' }}>
                <Text style={{ fontSize: '15px', color: '#555', fontWeight: 500 }}>ต้องแก้ไข / ตีกลับ</Text>
                <div style={{ width: '12px', height: '12px', backgroundColor: '#8b5cf6', borderRadius: '3px' }}></div>
              </div>
              <div style={{ fontSize: '28px', fontWeight: 'bold', color: '#003399', lineHeight: 1 }}>
                {activeData?.returnedItems ?? 0}
              </div>
            </Card>
          </Col>
        </Row>
      </Spin>
    </div>
  );
}