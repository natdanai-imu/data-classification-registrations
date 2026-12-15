"use client";
import React, { useState, useEffect, useCallback, useMemo } from 'react';
import { Form, Input, Select, Button, Table, Tag, Pagination, Row, Col, message, DatePicker, Cascader, Card, Typography } from 'antd';
import { EyeOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import DestructionEvidenceForm from '@/components/shared-components/Destruction/destruction';
import ApprovalDestruction from '@/components/shared-components/Destruction/approval-destruction';
import dayjs from 'dayjs';
import { MiddleApi } from '@/services/middle.service';
import { usePermission } from '@/config/PermissionContext';
import StatusBadge, { ScheduleStatusBadge,DestructionStatusBadge } from '@/components/shared-components/StatusBadge';

interface DocumentData {
  key: string;
  sequence: number;
  department: string;
  docName: string;
  makerName: string;
  docType: string;
  makerCode: string;
  status: string;
  validateStatus?: string;
  deleteDate: string;
  createdAt?: string;
}

interface DepartmentNode {
  id?: string;
  departmentCode?: string;
  departmentNameTh?: string;
  code?: string;
  name?: string;
  level: 'L1' | 'L2' | 'L3' | 'L4';
  children?: DepartmentNode[];
  headCode?: string;
  isActive?: boolean;
}

interface CascaderOption {
  value: string;
  label: string;
  children?: CascaderOption[];
}

export default function DestructionPage() {
  const currentYearStr = dayjs().format('YYYY');
  const [years, setYears] = useState<string[]>([]);
  const [form] = Form.useForm();

  const [selectedRecord, setSelectedRecord] = useState<DocumentData | null>(null);
  const [docTypes, setDocTypes] = useState<string[]>([]);
  const [deptTreeOptions, setDeptTreeOptions] = useState<CascaderOption[]>([]);

  const [loading, setLoading] = useState<boolean>(false);
  const [data, setData] = useState<DocumentData[]>([]);
  const [currentPage, setCurrentPage] = useState<number>(1);
  const [pageSize, setPageSize] = useState<number>(12);
  const { role } = usePermission();

  const [searchParams, setSearchParams] = useState<any>({
    year: currentYearStr,
    department: undefined,
    sequence: '',
    docName: '',
    makerName: '',
    docType: undefined,
    dateRange: null,
  });

  const buildDepartmentTree = (nodes: DepartmentNode[]): CascaderOption[] => {
    if (!Array.isArray(nodes)) return [];
    return nodes.map(node => ({
      value: node?.departmentCode || '',
      label: node?.departmentNameTh || node?.departmentCode || '',
      children: node?.children?.length ? buildDepartmentTree(node.children) : undefined,
    }));
  };

  const fetchDepartments = async () => {
    try {
      const res = await MiddleApi('/api/Master/departments', { method: 'GET' });
      const rawData = res?.data?.data ?? res?.data ?? res;

      if (Array.isArray(rawData)) {
        const tree = buildDepartmentTree(rawData);
        setDeptTreeOptions(tree);
      }
    } catch (error) {
      console.error("Fetch Departments Error:", error);
      message.error('ดึงข้อมูลโครงสร้างหน่วยงานไม่สำเร็จ');
    }
  };

  const fetchDocumentTypes = async () => {
    try {
      const res = await MiddleApi('/api/Master/document-types', { method: 'GET' });
      let typesData: string[] = [];
      const rawData = res?.data || res;

      if (rawData && rawData.value && Array.isArray(rawData.value)) {
        typesData = rawData.value;
      } else if (Array.isArray(rawData)) {
        typesData = rawData;
      }
      setDocTypes(typesData.filter((item) => typeof item === 'string' && item.trim() !== ''));
    } catch (error) {
      console.error("Fetch API Document Types Error:", error);
      message.error('ดึงข้อมูลประเภทเอกสารไม่สำเร็จ');
    }
  };

  const fetchSchedules = useCallback(async () => {
    setLoading(true);
    try {
      const res = await MiddleApi(`/api/Destruction/schedule`, {
        method: 'GET',
      });

      const rawData = res?.data || res;
      const items = rawData?.items || rawData?.data || (Array.isArray(rawData) ? rawData : []);

      let mappedData: DocumentData[] = items.map((item: any, index: number) => ({
        key: item.id || item.key || String(index + 1),
        sequence: item.sequence || index + 1,
        department: item.department || '',
        docName: item.docName || item.documentName || '',
        makerName: item.makerName || '',
        docType: item.docType || item.documentType || '',
        status: item.status || '-',
        validateStatus: item.validateStatus || '',
        destructionDate: item.destructionDate ? dayjs(item.destructionDate).format('DD/MM/YYYY') : '',
        createdAt: item.createdAt || item.documentDate || null,
        year: item.year ? String(item.year) : null,
      }));

      setData(mappedData);
    } catch (error) {
      console.error("Fetch Destruction Schedules Error:", error);
      message.error('ดึงข้อมูลการทำลายเอกสารไม่สำเร็จ');
      setData([]);
    } finally {
      setLoading(false);
    }
  }, []);

  const fetchYears = async () => {
    try {
      const res = await MiddleApi('/api/Master/years', { method: 'GET' });
      const rawData = res?.data || res;

      if (Array.isArray(rawData)) {
        setYears(rawData.map((y) => String(y)));
      } else if (rawData?.value && Array.isArray(rawData.value)) {
        setYears(rawData.value.map((y: any) => String(y)));
      }
    } catch (error) {
      console.error("Fetch Years Error:", error);
      message.error('ดึงข้อมูลปีไม่สำเร็จ');
    }
  };

  useEffect(() => {
    fetchDepartments();
    fetchDocumentTypes();
    fetchSchedules();
    fetchYears();
  }, [fetchSchedules]);

  const handleSearch = (values: any) => {
    setCurrentPage(1);

    const selectedDeptArray = values.department;
    const lastSelectedDept = selectedDeptArray && selectedDeptArray.length > 0
      ? selectedDeptArray[selectedDeptArray.length - 1]
      : undefined;

    setSearchParams({
      ...values,
      department: lastSelectedDept
    });
  };

  const filteredData = useMemo(() => {
    let result = data.filter((item: any) => {
      const itemYear = item.year || (item.createdAt ? dayjs(item.createdAt).format('YYYY') : "");
      const matchYear = searchParams.year ? itemYear === searchParams.year : true;

      const matchDept = searchParams.department
        ? String(item.department || '').toLowerCase().includes(searchParams.department.toLowerCase())
        : true;

      const matchSeq = searchParams.sequence
        ? String(item.sequence ?? '').includes(searchParams.sequence)
        : true;

      const matchDocName = searchParams.docName
        ? String(item.docName || '').toLowerCase().includes(searchParams.docName.toLowerCase())
        : true;

      const matchMaker = searchParams.makerName
        ? String(item.makerName || '').toLowerCase().includes(searchParams.makerName.toLowerCase())
        : true;

      const matchDocType = searchParams.docType
        ? String(item.docType || '').toLowerCase() === searchParams.docType.toLowerCase()
        : true;

      let matchDate = true;
      if (searchParams.dateRange && searchParams.dateRange[0] && searchParams.dateRange[1]) {
        const dateToCompare = item.destructionDate ? dayjs(item.destructionDate, 'DD/MM/YYYY') : (item.createdAt ? dayjs(item.createdAt) : null);

        if (dateToCompare && dateToCompare.isValid()) {
          const itemDate = dateToCompare.startOf('day');
          const startDate = searchParams.dateRange[0].startOf('day');
          const endDate = searchParams.dateRange[1].endOf('day');
          matchDate = (itemDate.isAfter(startDate) || itemDate.isSame(startDate)) &&
            (itemDate.isBefore(endDate) || itemDate.isSame(endDate));
        } else {
          matchDate = false;
        }
      }

      return matchYear && matchDept && matchSeq && matchDocName && matchMaker && matchDocType && matchDate;
    });

    const statusPriority: Record<string, number> = {
      'Overdue': 1,
      'Expired': 2,
      'Pending': 3,
    };

    result.sort((a, b) => {
      const priorityA = statusPriority[a.status] || 99;
      const priorityB = statusPriority[b.status] || 99;
      return priorityA - priorityB;
    });

    return result.map((item, index) => ({
      ...item,
      sequence: index + 1
    }));

  }, [data, searchParams]);

  const paginatedData = useMemo(() => {
    const startIndex = (currentPage - 1) * pageSize;
    return filteredData.slice(startIndex, startIndex + pageSize);
  }, [filteredData, currentPage, pageSize]);

  const handlePageChange = (page: number) => {
    setCurrentPage(page);
  };

  const handleNavigateToEvidence = (record: DocumentData) => {
    setSelectedRecord(record);
  };

  const handleBackToTable = () => {
    setSelectedRecord(null);
  };

  const columns: ColumnsType<DocumentData> = [
    {
      title: 'ลำดับ',
      dataIndex: 'sequence',
      key: 'sequence',
      align: 'center',
      width: 60,
      render: (_, __, index) => {
        const sequenceNumber = (currentPage - 1) * pageSize + index + 1;
        return <span style={{ color: '#555' }}>{sequenceNumber}</span>;
      },
    },
    {
      title: 'หน่วยงาน',
      dataIndex: 'department',
      key: 'department',
      align: 'center',
      width: 110,
      render: (text) => <span style={{ color: '#555' }}>{text || '-'}</span>,
    },
    {
      title: 'ชื่อเอกสาร',
      dataIndex: 'docName',
      key: 'docName',
      align: 'left',
      render: (text) => (
        <span
          style={{
            color: '#333',
            wordBreak: 'break-word',
            whiteSpace: 'normal',
            fontWeight: 500,
          }}
        >
          {text || '-'}
        </span>
      ),
    },
    {
      title: 'เจ้าของ',
      dataIndex: 'makerName',
      key: 'makerName',
      align: 'center',
      width: 120,
      render: (text) => <span style={{ color: '#555' }}>{text || '-'}</span>,
    },
    {
      title: 'ประเภทเอกสาร',
      dataIndex: 'docType',
      key: 'docType',
      align: 'center',
      width: 110,
      render: (text) => <span style={{ color: '#555' }}>{text || '-'}</span>,
    },
    {
      title: 'สถานะ',
      dataIndex: 'status',
      key: 'status',
      align: 'center',
      width: 110,
      render: (status: string) => (
        <div
          style={{
            display: 'flex',
            justifyContent: 'center',
            alignItems: 'center',
            whiteSpace: 'normal',
            wordBreak: 'break-word',
            lineHeight: '1.2',
          }}
        >
          <ScheduleStatusBadge
            status={status}
            style={{
              whiteSpace: 'normal',
              height: 'auto',
              padding: '4px 8px',
              textAlign: 'center',
              lineHeight: '1.2',
            }}
          />
        </div>
      ),
    },
    {
      title: 'สถานะการทำลาย',
      dataIndex: 'validateStatus',
      key: 'validateStatus',
      align: 'center',
      width: 130,
      render: (validateStatus: string) => {
        if (!validateStatus) return <span>-</span>;
        return (
          <div
            style={{
              display: 'flex',
              justifyContent: 'center',
              alignItems: 'center',
              whiteSpace: 'normal',
              wordBreak: 'break-word',
              lineHeight: '1.2',
            }}
          >
            <DestructionStatusBadge
              statusKey={validateStatus}
              style={{
                whiteSpace: 'normal',
                height: 'auto',
                padding: '4px 8px',
                textAlign: 'center',
                lineHeight: '1.2',
              }}
            />
          </div>
        );
      },
    },
    {
      title: 'วันที่ลบ',
      dataIndex: 'destructionDate',
      key: 'destructionDate',
      align: 'center',
      width: 105,
      render: (text) => <span style={{ color: '#555' }}>{text || '-'}</span>,
    },
    {
      title: 'การดำเนินการ',
      key: 'action',
      align: 'center',
      width: 90,
      render: (_, record) => (
        <Button
          type="text"
          icon={<EyeOutlined style={{ color: '#2b5cb3', fontSize: '16px' }} />}
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            margin: '0 auto',
            border: '1px solid #d9d9d9',
            borderRadius: '50%',
            width: '28px',
            height: '28px',
            padding: 0,
          }}
          onClick={() => handleNavigateToEvidence(record)}
        />
      ),
    },
  ];

  if (selectedRecord) {
    if (role === 'Maker') {
      return (
        <DestructionEvidenceForm
          recordData={selectedRecord}
          onBack={handleBackToTable}
        />
      );
    }
    else {
      return (
        <ApprovalDestruction
          recordData={selectedRecord}
          onBack={handleBackToTable}
          userRole={role ?? undefined}
        />
      );
    }
  }

  return (
    <div style={{ backgroundColor: '#F4F6F9', minHeight: '100vh', padding: '24px 24px', fontFamily: 'sans-serif' }}>
      <div style={{ width: '100%', margin: '0 auto' }}>

        <Row justify="space-between" align="middle" gutter={[16, 16]} style={{ marginBottom: 24 }}>
          <Col xs={24} sm={12}>
            <Typography.Title level={2} style={{ margin: 0, color: '#003399', fontWeight: 700, fontSize: '22px' }}>
              การทำลายข้อมูล
            </Typography.Title>
            <Typography.Text type="secondary">ค้นหาเอกสาร</Typography.Text>
          </Col>
        </Row>

        <Card variant="borderless" style={{ borderRadius: 16, marginBottom: 20, padding: '8px', boxShadow: '0 2px 8px rgba(0,0,0,0.02)' }}>
          <Form form={form} layout="vertical" initialValues={{ year: currentYearStr }} onFinish={handleSearch}>
            <Row gutter={[16, 0]}>
              <Col xs={24} sm={12} md={8} lg={6}>
                <Form.Item
                  name="year"
                  label={<span style={{ fontWeight: 500, color: '#444' }}>ปี</span>}
                  rules={[{ required: true }]}>
                  <Select
                    placeholder="โปรดเลือก"
                    style={{ height: 42 }}
                    allowClear
                    options={years.map((y) => ({ label: String(y), value: String(y) }))}
                  />
                </Form.Item >
              </Col>
            </Row>

            <Row gutter={[16, 0]}>
              <Col xs={24} sm={12} md={8}>
                <Form.Item label={<span style={{ fontWeight: 500, color: '#444' }}>หน่วยงาน</span>} name="department" style={{ marginBottom: '16px' }}>
                  <Cascader
                    options={deptTreeOptions}
                    placeholder="กรุณาระบุ (เลือกไล่ตามระดับ L1 - L4)"
                    style={{ width: '100%', height: 42 }}
                    changeOnSelect
                    allowClear
                  />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12} md={8}>
                <Form.Item label={<span style={{ fontWeight: 500, color: '#444' }}>ลำดับ</span>} name="sequence" style={{ marginBottom: '16px' }}>
                  <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 8 }} allowClear />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12} md={8}>
                <Form.Item label={<span style={{ fontWeight: 500, color: '#444' }}>ชื่อเอกสาร</span>} name="docName" style={{ marginBottom: '16px' }}>
                  <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 8 }} allowClear />
                </Form.Item>
              </Col>
            </Row>

            <Row gutter={[16, 0]}>
              <Col xs={24} sm={12} md={8}>
                <Form.Item label={<span style={{ fontWeight: 500, color: '#444' }}>เจ้าของ</span>} name="makerName" style={{ marginBottom: 0 }}>
                  <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 8 }} allowClear />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12} md={8}>
                <Form.Item label={<span style={{ fontWeight: 500, color: '#444' }}>ประเภทเอกสาร</span>} name="docType" style={{ marginBottom: 0 }}>
                  <Select placeholder="กรุณาระบุ" style={{ height: 42 }} allowClear>
                    {docTypes.map((typeName) => (
                      <Select.Option key={typeName} value={typeName}>
                        {typeName}
                      </Select.Option>
                    ))}
                  </Select>
                </Form.Item>
              </Col>
              <Col xs={24} sm={12} md={8}>
                <Form.Item label={<span style={{ fontWeight: 500, color: '#444' }}>วันที่ลบ</span>} name="dateRange" style={{ marginBottom: 0 }}>
                  <DatePicker.RangePicker
                    placeholder={['วันที่', 'สิ้นสุด']}
                    style={{ height: 42, width: '100%', borderRadius: 8 }}
                    format="DD/MM/YYYY"
                    allowClear
                  />
                </Form.Item>
              </Col>
            </Row>

            <Row justify="end" style={{ marginTop: 16 }}>
              <Col xs={24} sm={8} md={6} lg={4}>
                <Button
                  type="primary"
                  htmlType="submit"
                  block
                  style={{ height: 42, borderRadius: 8, backgroundColor: '#003399', fontWeight: 600, fontSize: '15px' }}
                >
                  ค้นหา
                </Button>
              </Col>
            </Row>
          </Form>
        </Card>

        <Card variant="borderless" styles={{ body: { padding: 0 } }} style={{ borderRadius: 12, overflow: 'hidden', boxShadow: '0 2px 8px rgba(0,0,0,0.02)' }}>
          <Table
            scroll={{ x: 1050 }}
            columns={columns}
            dataSource={paginatedData}
            loading={loading}
            bordered={false}
            pagination={false}
            locale={{ emptyText: 'ไม่พบข้อมูล' }}
          />

          <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', padding: '16px 24px', backgroundColor: '#ffffff', borderTop: '1px solid #f0f0f0', gap: '16px' }}>
            <div style={{ fontSize: '13px', color: '#8c8c8c' }}>
              แสดงจำนวนแถว: {paginatedData.length}
            </div>
            <div style={{ display: 'flex', alignItems: 'center', gap: '16px', flexWrap: 'wrap' }}>
              <Pagination
                size="small"
                total={filteredData.length}
                current={currentPage}
                pageSize={pageSize}
                onChange={handlePageChange}
                showSizeChanger={false}
              />
              <span style={{ fontSize: '13px', color: '#8c8c8c' }}>
                ผลลัพธ์ทั้งหมด {filteredData.length} รายการ
              </span>
            </div>
          </div>
        </Card>

      </div>
    </div>
  );
}