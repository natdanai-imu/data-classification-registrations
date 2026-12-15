'use client';
import { Button, Card, Col, Form, Input, Row, Select, Space, Table, Typography, message, DatePicker, Cascader } from 'antd';
import type { TableProps } from 'antd';
import { PlusOutlined, EyeOutlined, } from '@ant-design/icons';
import { useMemo, useState, useEffect } from 'react';
import Link from 'next/link';
import ViewDetail from '@/components/shared-components/Classificaion/viewdetail';
import ClassificationEdit from '@/components/shared-components/Classificaion/ClassificationEdit/ClassificationEdit';
import { useRouter } from 'next/navigation';
import ApprovalPage from './approval/approval';
import StatusBadge from '@/components/shared-components/StatusBadge';
import { MiddleApi } from '@/services/middle.service';
import { DocumentRecord } from '@/data/mockdata';
import dayjs from 'dayjs';
import ConfirmCloneModal from '@/components/shared-components/confirmpopup/ConfirmCloneModal';
import { usePermission } from '@/config/PermissionContext';

const PAGE_SIZE = 20;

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

export default function InboxPage() {
  const currentYearStr = dayjs().format('YYYY');
  const [years, setYears] = useState<string[]>([]);
  const { role } = usePermission();

  const [form] = Form.useForm();
  const [activeDetailId, setActiveDetailId] = useState<string | null>(null);
  const [activeMode, setActiveMode] = useState<'preview' | 'edit'>('preview');
  const [messageApi, contextHolder] = message.useMessage();
  const [currentPage, setCurrentPage] = useState(1);
  const router = useRouter();
  const [records, setRecords] = useState<DocumentRecord[]>([]);
  const [selectedSequence, setSelectedSequence] = useState<number | string>('-');

  const [docTypes, setDocTypes] = useState<string[]>([]);
  const [deptTreeOptions, setDeptTreeOptions] = useState<CascaderOption[]>([]);

  const [isCloneModalOpen, setIsCloneModalOpen] = useState(false);
  const [isCloning, setIsCloning] = useState(false);

  const [searchParams, setSearchParams] = useState<{
    year: string | undefined;
    department: string | undefined;
    sequenceNumber: string;
    documentName: string;
    owner: string;
    documentType: string | undefined;
    dateRange: [dayjs.Dayjs, dayjs.Dayjs] | null;
  }>({
    year: currentYearStr,
    department: undefined,
    sequenceNumber: '',
    documentName: '',
    owner: '',
    documentType: undefined,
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
      messageApi.error('ดึงข้อมูลโครงสร้างหน่วยงานไม่สำเร็จ');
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

      setDocTypes(typesData.filter(item => typeof item === 'string' && item.trim() !== ''));
    } catch (error) {
      console.error("Fetch API Document Types Error:", error);
      messageApi.error('ดึงข้อมูลประเภทเอกสารไม่สำเร็จ');
    }
  };

  const fetchInboxRecords = async () => {
    try {
      const res = await MiddleApi(`/api/Registration`, {
        method: 'GET',
      });

      console.group(' [DEBUG API] /api/Registration (Inbox Records)');
      console.log('RAW Response:', res);

      let apiData: any[] = [];
      if (res && res.data && Array.isArray(res.data)) {
        apiData = res.data;
      } else if (res && Array.isArray(res)) {
        apiData = res;
      }

      setRecords(apiData);
    } catch (error) {
      console.error("Fetch API Inbox Error:", error);
      messageApi.error('ดึงข้อมูลจากฐานข้อมูลหลักไม่สำเร็จ');
    }
  };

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
      messageApi.error('ดึงข้อมูลปีไม่สำเร็จ');
    }
  };

  useEffect(() => {
    fetchInboxRecords();
    fetchDocumentTypes();
    fetchDepartments();
    fetchYears();
  }, []);

  const handleDeleteRecord = (idToDelete: string) => {
    setRecords(prevRecords => prevRecords.filter(item => item.id !== idToDelete));
  };

  const previewColumns: TableProps<DocumentRecord>['columns'] = [
    {
      title: 'ลำดับ',
      key: 'sequenceNumber',
      align: 'center',
      width: 60,
      render: (_: any, record: DocumentRecord, index: number) => {
        const currentSeq = (currentPage - 1) * PAGE_SIZE + (index + 1);
        return (
          <Button
            type="text"
            onClick={() => {
              setActiveDetailId(record.id);
              setActiveMode('preview');
              setSelectedSequence(currentSeq);
            }}
          >
            {currentSeq}
          </Button>
        );
      }
    },
    {
      title: 'ชื่อเอกสาร',
      dataIndex: 'documentName',
      key: 'documentName',
      align: 'left',
      width: 220,
      render: (value) => value || '(ไม่มีชื่อเอกสาร)'
    },
    {
      title: 'หน่วยงาน',
      dataIndex: 'department',
      key: 'department',
      align: 'center',
      width: 120,
      render: (value) => value || '-'
    },
    {
      title: 'เจ้าของเอกสาร',
      key: 'owner',
      align: 'center',
      width: 140,
      render: (_, rec: any) => rec.loginName || rec.makerName || '-'
    },
    {
      title: 'ประเภทเอกสาร',
      dataIndex: 'documentType',
      key: 'documentType',
      align: 'center',
      width: 140,
      render: (value) => value || '-'
    },
    {
      title: 'วันที่เก็บข้อมูลเอกสาร',
      dataIndex: 'documentDate',
      align: 'center',
      width: 130,
      render: (value: string) => value ? dayjs(value).format('DD/MM/YYYY') : "-"
    },
    {
      title: 'สถานะการตรวจสอบเอกสาร',
      dataIndex: 'validateStatus',
      key: 'status',
      align: 'center',
      width: 160,
      render: (value: string) => (
        <StatusBadge statusKey={value} style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', width: '100%', }} />),
    },
    
    {
      title: 'การดำเนินการ',
      key: 'action',
      align: 'center',
      width: 100,
      render: (_: any, record: DocumentRecord, index: number) => {
        const currentSeq = (currentPage - 1) * PAGE_SIZE + (index + 1);
        return (
          <Button
            type="text"
            icon={<EyeOutlined style={{ color: '#1A56DB', fontSize: 18 }} />}
            onClick={() => {
              setActiveDetailId(record.id);
              setActiveMode('preview');
              setSelectedSequence(currentSeq);
            }}
          />
        );
      },
    },
  ];

  const [selectedRowKeys, setSelectedRowKeys] = useState<React.Key[]>([]);

  const handleCopyData = () => {
    if (selectedRowKeys.length === 0) {
      messageApi.warning('กรุณาเลือกรายการที่ต้องการทำสำเนา');
      return;
    }
    setIsCloneModalOpen(true);
  };

  const executeCloneData = async () => {
    try {
      setIsCloning(true);

      const payload = {
        selectedIds: selectedRowKeys as string[],
        targetYear: Number(currentYearStr)
      };

      const res = await MiddleApi('/api/Registration/CloneDataMultiple', {
        method: 'POST',
        body: JSON.stringify(payload)
      });

      messageApi.success(`ทำการสำเนา ${selectedRowKeys.length} รายการสำเร็จ`);
      setIsCloneModalOpen(false);
      setSelectedRowKeys([]);
      fetchInboxRecords();

    } catch (error) {
      console.error("Clone Data Error:", error);
      messageApi.error('เกิดข้อผิดพลาดในการทำสำเนาข้อมูล');
    } finally {
      setIsCloning(false);
    }
  };

  const handleSearch = () => {
    const values = form.getFieldsValue();

    const selectedDeptArray = values.departmentCascader;
    const lastSelectedDept = selectedDeptArray && selectedDeptArray.length > 0
      ? selectedDeptArray[selectedDeptArray.length - 1]
      : undefined;

    setSearchParams({
      year: values.year,
      department: lastSelectedDept,
      sequenceNumber: values.sequenceNumber || '',
      documentName: values.documentName || '',
      owner: values.owner || '',
      documentType: values.documentType,
      dateRange: values.dateRange || null,
    });
  };

  const [viewState, setViewState] = useState<'list' | 'preview' | 'edit' | 'approval'>('list');

  const filteredData = useMemo(() => {
    return records.filter((item: any) => {
      const itemYear = item.documentDate ? dayjs(item.documentDate).format('YYYY') : "";
      const matchYear = searchParams.year ? itemYear === searchParams.year : true;
      const matchDept = searchParams.department ? String(item.department || '').toLowerCase().includes(searchParams.department.toLowerCase()) : true;
      const matchSeq = searchParams.sequenceNumber ? String(item.sequenceNumber ?? '').includes(searchParams.sequenceNumber) : true;
      const matchDocName = searchParams.documentName ? String(item.documentName || '').toLowerCase().includes(searchParams.documentName.toLowerCase()) : true;
      const currentOwner = String(item.loginName || item.makerName || '');
      const matchOwner = currentOwner.toLowerCase().includes(searchParams.owner.toLowerCase());
      const matchDataType = searchParams.documentType
        ? String(item.documentType || '').toLowerCase() === searchParams.documentType.toLowerCase()
        : true;
      let matchDate = true;
      if (searchParams.dateRange && searchParams.dateRange[0] && searchParams.dateRange[1]) {
        if (item.documentDate) {
          const itemDate = dayjs(item.documentDate).startOf('day');
          const startDate = searchParams.dateRange[0].startOf('day');
          const endDate = searchParams.dateRange[1].endOf('day');
          matchDate = (itemDate.isAfter(startDate) || itemDate.isSame(startDate)) &&
            (itemDate.isBefore(endDate) || itemDate.isSame(endDate));
        } else {
          matchDate = false;
        }
      }

      return matchYear && matchDept && matchSeq && matchDocName && matchOwner && matchDataType && matchDate;
    });
  }, [searchParams, records]);

  const selectedRecord = records.find(item => item.id === activeDetailId);

  if (activeDetailId) {
    if (activeMode === 'edit') {
      return <ClassificationEdit dataId={activeDetailId} onBack={() => setActiveMode('preview')} />;
    }
    if (viewState === 'approval') {
      return <ApprovalPage onBack={() => setViewState('preview')} />;
    }

    return (
      <div style={{ backgroundColor: '#F4F6F9', minHeight: '100vh', padding: '24px 16px' }}>
        {contextHolder}
        <ViewDetail
          dataId={activeDetailId!}
          initialData={selectedRecord}
          displaySequence={selectedSequence}
          onBack={() => {
            setActiveDetailId(null);
            setActiveMode('preview');
            setViewState('list');
          }}
          onDelete={handleDeleteRecord}
          onEditClick={() => setActiveMode('edit')}
          onGoToApproval={() => {
            setViewState('approval');
            router.push(`/applications/classification/approval?id=${activeDetailId}&seq=${selectedSequence}`);
          }}
        />
      </div>
    );
  }
  
  return (
    <div style={{ backgroundColor: '#F4F6F9', minHeight: '100vh', padding: '24px 16px' }}>
      {contextHolder}

      <ConfirmCloneModal
        open={isCloneModalOpen}
        onConfirm={executeCloneData}
        onCancel={() => setIsCloneModalOpen(false)}
        isLoading={isCloning}
        sourceYear={searchParams.year || String(Number(currentYearStr) - 1)}
        targetYear={Number(currentYearStr)}
      />

      <Row justify="space-between" align="middle" gutter={[16, 16]} style={{ marginBottom: 24 }}>
        <Col xs={24} sm={12}>
          <Typography.Title level={2} style={{ margin: 0, color: '#003399', fontWeight: 700, fontSize: '22px' }}>
            การจำแนกข้อมูล
          </Typography.Title>
          <Typography.Text type="secondary">ค้นหาเอกสาร</Typography.Text>
        </Col>
        <Col xs={24} sm={12} style={{ textAlign: 'right' }}>
          <Space size="middle" style={{ width: '100%', justifyContent: 'flex-end', flexWrap: 'wrap' }}>
            {(role === 'Maker' || role === 'Admin') && (
              <Link href="/applications/classification/bulkImport">
                <Button
                  type="primary"
                  style={{
                    borderRadius: 6,
                    padding: '0 16px',
                    height: 42,
                    backgroundColor: '#003399',
                    fontWeight: 600
                  }}
                >
                  นำเข้าข้อมูล
                </Button>
              </Link>
            )}
            {(role === 'Maker' || role === 'Admin') && (
              <Button type="primary" href="/applications/classification/create" icon={<PlusOutlined />} style={{ borderRadius: 6, padding: '0 16px', height: 42, backgroundColor: '#003399', fontWeight: 600 }}>
                สร้างทะเบียนข้อมูล
              </Button>
            )}
          </Space>
        </Col>
      </Row>

      <Card variant="borderless" style={{ borderRadius: 16, marginBottom: 16, padding: '8px' }}>
        <div>
          <Form form={form} layout="vertical" initialValues={{ year: currentYearStr }} onFinish={handleSearch}>

            <div
              style={{
                border: '1px solid #D9D9D9', 
                borderRadius: '12px',
                padding: '24px 24px 8px 24px',
                backgroundColor: '#FFFFFF',
                marginBottom: '16px', 
              }}
            >
              <Row gutter={[24, 0]}>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item
                    name="year"
                    label={<span style={{ fontWeight: 500, color: '#444' }}>ปี</span>}
                    rules={[{ required: true }]}
                  >
                    <Select
                      placeholder="โปรดเลือก"
                      style={{ height: 40 }}
                      allowClear
                      options={years.map((y) => ({ label: String(y), value: String(y) }))}
                    />
                  </Form.Item>
                </Col>
              </Row>

              <Row gutter={[24, 0]}>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item name="sequenceNumber" label={<span style={{ fontWeight: 500, color: '#444' }}>ลำดับ</span>}>
                    <Input placeholder="กรุณาระบุ" style={{ height: 40, borderRadius: 6 }} allowClear />
                  </Form.Item>
                </Col>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item name="documentName" label={<span style={{ fontWeight: 500, color: '#444' }}>ชื่อเอกสาร</span>}>
                    <Input placeholder="กรุณาระบุ" style={{ height: 40, borderRadius: 6 }} allowClear />
                  </Form.Item>
                </Col>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item name="departmentCascader" label={<span style={{ fontWeight: 500, color: '#444' }}>หน่วยงาน</span>}>
                    <Cascader
                      options={deptTreeOptions}
                      placeholder="กรุณาระบุ"
                      style={{ width: '100%', height: 40 }}
                      changeOnSelect
                      allowClear
                    />
                  </Form.Item>
                </Col>
              </Row>

              <Row gutter={[24, 0]}>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item name="owner" label={<span style={{ fontWeight: 500, color: '#444' }}>เจ้าของเอกสาร</span>}>
                    <Input placeholder="กรุณาระบุ" style={{ height: 40, borderRadius: 6 }} allowClear />
                  </Form.Item>
                </Col>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item name="documentType" label={<span style={{ fontWeight: 500, color: '#444' }}>ประเภทเอกสาร</span>}>
                    <Select
                      placeholder="กรุณาระบุ"
                      style={{ height: 40 }}
                      allowClear
                      options={docTypes.map((typeName) => ({
                        label: typeName,
                        value: typeName,
                      }))}
                    />
                  </Form.Item>
                </Col>
                <Col xs={24} sm={12} md={8}>
                  <Form.Item name="dateRange" label={<span style={{ fontWeight: 500, color: '#444' }}>วันที่เก็บข้อมูลเอกสาร</span>}>
                    <DatePicker.RangePicker
                      placeholder={['วันที่', 'สิ้นสุด']}
                      style={{ height: 40, width: '100%', borderRadius: 6 }}
                      format="DD/MM/YYYY"
                      allowClear
                    />
                  </Form.Item>
                </Col>
              </Row>
            </div>
            <Row justify="end">
              <Col>
                <Button
                  type="primary"
                  htmlType="submit"
                  style={{
                    height: 40,
                    borderRadius: 8,
                    backgroundColor: '#003399',
                    fontWeight: 500,
                    padding: '0 24px',
                    fontSize: '15px'
                  }}
                >
                  ค้นหา
                </Button>
              </Col>
            </Row>
          </Form>
        </div>
      </Card>


      <Row justify="end" style={{ marginBottom: 26,marginTop:40 }}>
        <Col xs={24} sm={8} md={6} lg={4}>
          {(role === 'Maker' || role === 'Admin') && (
            <Button
              type="primary"
              block
              onClick={handleCopyData}
              style={{
                backgroundColor: '#003399',
                borderRadius: 8,
                height: 40,
                padding: '0 24px',
                fontWeight: 600,
                fontSize: '14px',
              }}
            >
              ทำสำเนาข้อมูล
            </Button>
          )}
        </Col>
      </Row>

      <Card variant="borderless" styles={{ body: { padding: 0 } }} style={{ borderRadius: 12, overflow: 'hidden' }}>
        <Table
          rowKey="id"
          scroll={{ x: 1050 }}
          rowSelection={{
            selectedRowKeys,
            onChange: (newSelectedRowKeys: React.Key[]) => {
              setSelectedRowKeys(newSelectedRowKeys);
            },
            columnWidth: 110,
            columnTitle: (
              <div style={{ display: 'flex', alignItems: 'center', gap: 6, justifyContent: 'center' }}>
                <input
                  type="checkbox"
                  checked={
                    filteredData.length > 0 &&
                    selectedRowKeys.length === filteredData.length
                  }
                  onChange={(e) => {
                    if (e.target.checked) {
                      const allKeys = filteredData.map((item) => item.id);
                      setSelectedRowKeys(allKeys);
                    } else {
                      setSelectedRowKeys([]);
                    }
                  }}
                  style={{ cursor: 'pointer', width: 16, height: 16 }}
                />
                <span style={{ fontSize: '13px' }}>เลือกทั้งหมด</span>
              </div>
            ),
          }}
          columns={previewColumns}
          dataSource={filteredData}
          bordered={true}
          pagination={{
            current: currentPage,
            pageSize: PAGE_SIZE,
            showSizeChanger: false,
            onChange: (page) => setCurrentPage(page),
          }}
          footer={() => (
            <Row justify="space-between" align="middle" style={{ width: '100%', padding: '0 8px' }}>
              <Col>
                <Typography.Text type="secondary" style={{ fontSize: '14px' }}>
                  แสดงจำนวนแถว: {filteredData.length}
                </Typography.Text>
              </Col>
            </Row>
          )}
        />
      </Card>
    </div>
  );
}