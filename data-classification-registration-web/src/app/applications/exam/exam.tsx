'use client';

import {
  Avatar,
  Badge,
  Button,
  Card,
  Col,
  FloatButton,
  Form,
  Input,
  InputNumber,
  Modal,
  Progress,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Typography,
  message,
} from 'antd';
import type { TableProps } from 'antd';
import {
  DeleteOutlined,
  EditOutlined,
  PlusOutlined,
  CalendarOutlined,
  SearchOutlined,
  UserOutlined,
} from '@ant-design/icons';
import { useMemo, useState } from 'react';
import { MiddleApi } from '@/services/middle.service';

interface ExamRecord {
  id: string;
  title: string;
  owner: string;
  category: string;
  date: string;
  status: 'draft' | 'review' | 'approved' | 'completed';
  progress: number;
}

const examData: ExamRecord[] = [
  {
    id: 'EX-2401',
    title: 'ข้อมูลเอกสารประกอบการลงทะเบียน',
    owner: 'K. Ploy',
    category: 'Registration',
    date: '18 Jun 2026',
    status: 'approved',
    progress: 100,
  },
  {
    id: 'EX-2402',
    title: 'ตรวจสอบชุดข้อมูลผู้ใช้งานใหม่',
    owner: 'K. Earth',
    category: 'Validation',
    date: '19 Jun 2026',
    status: 'review',
    progress: 68,
  },
  {
    id: 'EX-2403',
    title: 'สรุปความครบถ้วนของฟอร์ม',
    owner: 'K. Mint',
    category: 'Audit',
    date: '20 Jun 2026',
    status: 'draft',
    progress: 32,
  },
  {
    id: 'EX-2404',
    title: 'อนุมัติรอบสุดท้ายก่อนเผยแพร่',
    owner: 'K. Nui',
    category: 'Approval',
    date: '21 Jun 2026',
    status: 'completed',
    progress: 100,
  },
  {
    id: 'EX-2405',
    title: 'ทวนสอบข้อมูลที่ถูกปิดรายการ',
    owner: 'K. Film',
    category: 'Archive',
    date: '22 Jun 2026',
    status: 'review',
    progress: 84,
  },
];

const statusMeta: Record<ExamRecord['status'], { color: string; text: string }> = {
  draft: { color: 'gold', text: 'Draft' },
  review: { color: 'processing', text: 'Review' },
  approved: { color: 'blue', text: 'Approved' },
  completed: { color: 'success', text: 'Completed' },
};

export default function ExamPage() {
  const [keyword, setKeyword] = useState('');
  const [records, setRecords] = useState<ExamRecord[]>(examData);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingRecordId, setEditingRecordId] = useState<string | null>(null);
  const [form] = Form.useForm<ExamRecord>();
  const [messageApi, contextHolder] = message.useMessage();

  const statusOptions: ExamRecord['status'][] = ['draft', 'review', 'approved', 'completed'];

  const openCreateModal = () => {
    setEditingRecordId(null);
    form.resetFields();
    form.setFieldsValue({
      progress: 0,
      status: 'draft',
    });
    setIsModalOpen(true);
  };

  const openEditModal = async (record: ExamRecord) => {

    // exam get
    // var res = await MiddleApi(`/api/exam/${record.id}`, {
    //   method: 'GET',
    // }); 

    // exam post
    // var res = await MiddleApi(`/api/exam`, {
    //   method: 'POST',
    //   body: JSON.stringify(record),
    // });

    setEditingRecordId(record.id);
    form.setFieldsValue(record);
    setIsModalOpen(true);
  };

  const handleDelete = (recordId: string) => {
    setRecords((prev) => prev.filter((item) => item.id !== recordId));
    messageApi.success('Delete record successfully');
  };

  const handleSubmit = async () => {
    const values = await form.validateFields();

    if (editingRecordId) {
      setRecords((prev) =>
        prev.map((item) => (item.id === editingRecordId ? { ...values, id: editingRecordId } : item))
      );
      messageApi.success('Update record successfully');
    } else {
      const generatedId = `EX-${Date.now().toString().slice(-6)}`;
      setRecords((prev) => [{ ...values, id: generatedId }, ...prev]);
      messageApi.success('Add record successfully');
    }

    setIsModalOpen(false);
  };

  const filteredData = useMemo(() => {
    const lowerKeyword = keyword.trim().toLowerCase();

    if (!lowerKeyword) {
      return records;
    }

    return records.filter((item) => {
      return [item.id, item.title, item.owner, item.category, item.status]
        .join(' ')
        .toLowerCase()
        .includes(lowerKeyword);
    });
  }, [keyword, records]);

  const columns: TableProps<ExamRecord>['columns'] = [
    {
      title: 'Exam ID',
      dataIndex: 'id',
      key: 'id',
      width: 130,
      render: (value: string) => <Typography.Text strong>{value}</Typography.Text>,
    },
    {
      title: 'Title',
      dataIndex: 'title',
      key: 'title',
      render: (value: string) => (
        <Space direction="vertical" size={0}>
          <Typography.Text strong>{value}</Typography.Text>
          <Typography.Text type="secondary">Data Classification Registration</Typography.Text>
        </Space>
      ),
    },
    {
      title: 'Owner',
      dataIndex: 'owner',
      key: 'owner',
      width: 120,
      render: (value: string) => (
        <Space>
          <Avatar size={24} icon={<UserOutlined />} />
          <span>{value}</span>
        </Space>
      ),
    },
    {
      title: 'Category',
      dataIndex: 'category',
      key: 'category',
      width: 120,
      render: (value: string) => <Tag color="geekblue">{value}</Tag>,
    },
    {
      title: 'Progress',
      dataIndex: 'progress',
      key: 'progress',
      width: 160,
      render: (value: number) => <Progress percent={value} size="small" />,
    },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      width: 120,
      render: (value: ExamRecord['status']) => (
        <Badge status={statusMeta[value].color as any} text={statusMeta[value].text} />
      ),
    },
    {
      title: 'Date',
      dataIndex: 'date',
      key: 'date',
      width: 120,
      render: (value: string) => (
        <Space>
          <CalendarOutlined />
          <span>{value}</span>
        </Space>
      ),
    },
    {
      title: 'Actions',
      key: 'actions',
      width: 170,
      render: (_, record) => (
        <Space>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEditModal(record)}>
            Edit
          </Button>
          <Button
            size="small"
            danger
            icon={<DeleteOutlined />}
            onClick={() => handleDelete(record.id)}
          >
            Delete
          </Button>
        </Space>
      ),
    },
  ];

  return (
    <div
      style={{
        minHeight: '100vh',
      }}
    >
      {contextHolder}
      <div style={{ margin: '0 auto'}}>

        <Row gutter={[24, 24]} style={{ marginTop: 16 }}>
          <Col xs={24} xl={24}>
            <Card
              bordered={false}
              title="Exam records"
              extra={
                <Space>
                  <Input
                    allowClear
                    placeholder="Search by id, title, owner, category..."
                    prefix={<SearchOutlined />}
                    value={keyword}
                    onChange={(event) => setKeyword(event.target.value)}
                    style={{ width: 320 }}
                  />
                  <Button type="primary" icon={<PlusOutlined />} onClick={openCreateModal}>
                    Add
                  </Button>
                </Space>
              }
              style={{ borderRadius: 18 }}
            >
              <Table
                rowKey="id"
                size="middle"
                columns={columns}
                dataSource={filteredData}
                pagination={{ pageSize: 5, showSizeChanger: false }}
              />
            </Card>
          </Col>
        </Row>
      </div>

      <Modal
        title={editingRecordId ? 'Update exam record' : 'Add exam record'}
        open={isModalOpen}
        onCancel={() => setIsModalOpen(false)}
        onOk={handleSubmit}
        okText={editingRecordId ? 'Update' : 'Add'}
      >
        <Form form={form} layout="vertical" preserve={false}>
          <Form.Item
            label="Title"
            name="title"
            rules={[{ required: true, message: 'Please enter title' }]}
          >
            <Input placeholder="Title" />
          </Form.Item>
          <Form.Item
            label="Owner"
            name="owner"
            rules={[{ required: true, message: 'Please enter owner' }]}
          >
            <Input placeholder="Owner" />
          </Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item
                label="Category"
                name="category"
                rules={[{ required: true, message: 'Please enter category' }]}
              >
                <Input placeholder="Category" />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item
                label="Date"
                name="date"
                rules={[{ required: true, message: 'Please enter date' }]}
              >
                <Input placeholder="18 Jun 2026" />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item
                label="Status"
                name="status"
                rules={[{ required: true, message: 'Please select status' }]}
              >
                <Select
                  options={statusOptions.map((status) => ({
                    value: status,
                    label: statusMeta[status].text,
                  }))}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item
                label="Progress"
                name="progress"
                rules={[{ required: true, message: 'Please enter progress' }]}
              >
                <InputNumber min={0} max={100} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <FloatButton.BackTop />
    </div>
  );
}
