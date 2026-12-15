"use client";
import React, { useEffect, useState } from 'react';
import { Form, Input, Select, Button, Row, Col, DatePicker, message } from 'antd';
import dayjs from 'dayjs';
import { MiddleApi } from '@/services/middle.service';

interface DataFormProps {
  dataId?: string;
  onNext: (values: any) => void;
  onSaveDraft: (values: any) => void;
  initialValues?: any;
  loading?: boolean;
}

export default function DataForm({ dataId, onNext, onSaveDraft, initialValues = {}, loading = false }: DataFormProps) {
  const [form] = Form.useForm();
  const selectedRole = Form.useWatch('selectedRole', form);

  const [docTypes, setDocTypes] = useState<string[]>([]);
  const [dataRoles, setDataRoles] = useState<string[]>([]);
  const [classLevels, setClassLevels] = useState<string[]>([]);
  const [classReasons, setClassReasons] = useState<string[]>([]);
  const [standardAnswers, setStandardAnswers] = useState<string[]>([]);

  const fetchDocumentTypes = async () => {
    try {
      const res = await MiddleApi('/api/Master/document-types', {
        method: 'GET',
      });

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
      message.error('ดึงข้อมูลประเภทเอกสารไม่สำเร็จ');
    }
  };

  const fetchDataRoles = async () => {
    try {
      const res = await MiddleApi('/api/Master/data-roles', {
        method: 'GET',
      });

      let rolesData: string[] = [];
      const rawData = res?.data || res;

      if (rawData && rawData.value && Array.isArray(rawData.value)) {
        rolesData = rawData.value;
      } else if (Array.isArray(rawData)) {
        rolesData = rawData;
      }
      setDataRoles(rolesData.filter(item => typeof item === 'string' && item.trim() !== ''));
    } catch (error) {
      console.error("Fetch API Data Roles Error:", error);
      message.error('ดึงข้อมูลบทบาทความรับผิดชอบไม่สำเร็จ');
    }
  };

  const fetchClassificationLevels = async () => {
    try {
      const res = await MiddleApi('/api/Master/classification-levels', {
        method: 'GET',
      });

      let levelsData: string[] = [];
      const rawData = res?.data || res;

      if (rawData && rawData.value && Array.isArray(rawData.value)) {
        levelsData = rawData.value;
      } else if (Array.isArray(rawData)) {
        levelsData = rawData;
      }

      setClassLevels(levelsData.filter(item => typeof item === 'string' && item.trim() !== ''));
    } catch (error) {
      console.error("Fetch API Classification Levels Error:", error);
      message.error('ดึงข้อมูลการจัดชั้นเอกสารไม่สำเร็จ');
    }
  };

  const fetchClassificationReasons = async () => {
    try {
      const res = await MiddleApi('/api/Master/classification-reasons', {
        method: 'GET',
      });

      let reasonsData: string[] = [];
      const rawData = res?.data || res;

      if (rawData && rawData.value && Array.isArray(rawData.value)) {
        reasonsData = rawData.value;
      } else if (Array.isArray(rawData)) {
        reasonsData = rawData;
      }

      setClassReasons(reasonsData.filter(item => typeof item === 'string' && item.trim() !== ''));
    } catch (error) {
      console.error("Fetch API Classification Reasons Error:", error);
      message.error('ดึงข้อมูลเหตุผลการกำหนดชั้นความลับไม่สำเร็จ');
    }
  };

  const fetchStandardAnswers = async () => {
    try {
      const res = await MiddleApi('/api/Master/standard-answers', {
        method: 'GET',
      });

      let answersData: string[] = [];
      const rawData = res?.data || res;

      if (rawData && rawData.value && Array.isArray(rawData.value)) {
        answersData = rawData.value;
      } else if (Array.isArray(rawData)) {
        answersData = rawData;
      }

      setStandardAnswers(answersData.filter(item => typeof item === 'string' && item.trim() !== ''));
    } catch (error) {
      console.error("Fetch API Standard Answers Error:", error);
      message.error('ดึงข้อมูลการทำสำเนาไม่สำเร็จ');
    }
  };

  useEffect(() => {

    fetchDocumentTypes();
    fetchDataRoles();
    fetchClassificationLevels();
    fetchClassificationReasons();
    fetchStandardAnswers();
  }, []);

  useEffect(() => {
    if (initialValues && Object.keys(initialValues).length > 0) {
      const dbAssociatedDept = Array.isArray(initialValues.AssociatedOwnerDept)
        ? initialValues.AssociatedOwnerDept[0]
        : initialValues.associatedOwnerDept;

      const rawDate = initialValues.DocumentDate || initialValues.documentDate;

      form.setFieldsValue({
        documentName: initialValues.DocumentName || initialValues.documentName,
        documentDate: rawDate ? dayjs(rawDate) : null,
        documentType: initialValues.DocumentType || initialValues.documentType,
        hasCopy: initialValues.HasCopies || initialValues.hasCopies || initialValues.hasCopy,
        classification: initialValues.ClassificationLevel || initialValues.classificationLevel || initialValues.classification,
        reason: initialValues.ClassificationReason || initialValues.classificationReason || initialValues.reason,
        documentDetail: initialValues.DataDescription || initialValues.dataDescription || initialValues.documentDetail,
        purpose: initialValues.Purpose || initialValues.purpose,
        selectedRole: initialValues.DataRole || initialValues.dataRole || initialValues.selectedRole,
        dataOwnerName: dbAssociatedDept === 'N/A' || dbAssociatedDept === '-' ? '' : dbAssociatedDept
      });
    }
  }, [initialValues, form]);

  const getCleanedValues = (values: any) => {
    const formattedDate = values.documentDate ? values.documentDate.format('YYYY-MM-DD') : '';
    return {
      ...values,
      documentDate: formattedDate,
      associatedOwnerDept: values.selectedRole === 'Data User' ? values.dataOwnerName : "N/A"
    };
  };

  const handleFinish = (values: any) => {
    localStorage.setItem("TEMP_STEP1_docName", values.documentName || "");
    localStorage.setItem("TEMP_STEP1_docType", values.documentType || "Both");

    onNext(getCleanedValues(values));
  };

  const handleNextClick = () => {
    const currentValues = form.getFieldsValue();

    localStorage.setItem("TEMP_STEP1_docName", currentValues.documentName || "");
    localStorage.setItem("TEMP_STEP1_docType", currentValues.documentType || "Both");

    onNext(getCleanedValues(currentValues));
  };

  const handleDraftClick = () => {
    const currentValues = form.getFieldsValue();
    onSaveDraft(getCleanedValues(currentValues));
  };

  return (
    <Form
      form={form}
      layout="vertical"
      onFinish={handleFinish}
      requiredMark={false}
      style={{ background: '#fff', padding: '32px', borderRadius: '8px', boxShadow: '0 2px 8px rgba(0,0,0,0.05)', fontFamily: 'sans-serif' }}
    >
      <h3 style={{ margin: '0 0 24px 0', fontSize: '20px', color: '#333', fontWeight: 600 }}>
        {dataId ? `แก้ไขข้อมูลทั่วไป (ID: ${dataId})` : "ข้อมูล"}
      </h3>
      <div style={{ border: '1px solid #e8e8e8', borderRadius: '8px', padding: '36px', marginBottom: '24px' }}>

        <Row gutter={24}>
          <Col span={12}>
            <Form.Item
              name="documentName"
              label={<span>ชื่อเอกสาร/ข้อมูล <span style={{ color: '#ff4d4f' }}>*</span></span>}
              rules={[{ required: true, message: 'กรุณาระบุชื่อเอกสาร' }]}
            >
              <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 6 }} />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item name="documentDate" label="วันที่เก็บข้อมูลเอกสาร">
              <DatePicker
                placeholder="กรุณาระบุ"
                style={{ width: '100%', height: 42, borderRadius: 6 }}
                format="DD/MM/YYYY"
              />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={24}>
          <Col span={12}>
            <Form.Item
              name="documentType"
              label={<span>ประเภทเอกสาร/ข้อมูล <span style={{ color: '#ff4d4f' }}>*</span></span>}
              rules={[{ required: true, message: 'กรุณาระบุประเภทเอกสาร/ข้อมูล' }]}
            >
              <Select placeholder="โปรดเลือก" style={{ height: 42 }} allowClear>
                {docTypes.map((typeName) => (
                  <Select.Option key={typeName} value={typeName}>
                    {typeName}
                  </Select.Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name="hasCopy"
              label={<span>มีการทำสำเนาข้อมูลหรือไม่ <span style={{ color: '#ff4d4f' }}>*</span></span>}
              rules={[{ required: true, message: 'กรุณาระบุมีการทำสำเนาข้อมูลหรือไม่' }]}
            >
              <Select placeholder="โปรดเลือก" style={{ height: 42 }} allowClear>
                {standardAnswers.map((answer) => (
                  <Select.Option key={answer} value={answer}>
                    {answer}
                  </Select.Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={24}>
          <Col span={12}>
            <Form.Item
              name="classification"
              label={<span>การจัดชั้นของเอกสาร/ข้อมูล <span style={{ color: '#ff4d4f' }}>*</span> <span style={{ color: '#bfbfbf', fontSize: '12px', fontWeight: 'normal' }}>(กรุณาเลือกตอบ)</span></span>}
              rules={[{ required: true, message: 'กรุณาเลือกการจัดชั้นของเอกสาร' }]}
            >
              <Select placeholder="โปรดเลือก" style={{ height: 42 }} allowClear>
                {classLevels.map((levelName) => (
                  <Select.Option key={levelName} value={levelName}>
                    {levelName}
                  </Select.Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name="reason"
              label={<span>เหตุผลในการกำหนดชั้นความลับ <span style={{ color: '#ff4d4f' }}>*</span></span>}
              rules={[{ required: true, message: 'กรุณาเลือกเหตุผล' }]}
            >
              <Select placeholder="โปรดเลือก" style={{ height: 42 }} allowClear>
                {classReasons.map((reasonName) => (
                  <Select.Option key={reasonName} value={reasonName}>
                    {reasonName}
                  </Select.Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={24}>
          <Col span={12}>
            <Form.Item
              name="documentDetail"
              label={<span>รายละเอียดของเอกสาร/ข้อมูล <span style={{ color: '#ff4d4f' }}>*</span></span>}
              rules={[{ required: true, message: 'กรุณาระบุรายละเอียดของเอกสาร/ข้อมูล' }]}
            >
              <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 6 }} />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item
              name="purpose"
              label={<span>วัตถุประสงค์ (ความจำเป็นในการจัดทำ/ใช้ข้อมูล) <span style={{ color: '#ff4d4f' }}>*</span></span>}
              rules={[{ required: true, message: 'กรุณาระบุวัตถุประสงค์' }]}
            >
              <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 6 }} />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={24}>
          <Col span={12}>
            <Form.Item
              name="selectedRole"
              label={<span>บทบาทและความรับผิดชอบ <span style={{ color: '#ff4d4f' }}>*</span> <span style={{ color: '#bfbfbf', fontSize: '12px', fontWeight: 'normal' }}>(กรุณาเลือกตอบ)</span></span>}
              rules={[{ required: true, message: 'กรุณาเลือกบทบาทและความรับผิดชอบ' }]}
            >
              <Select placeholder="โปรดเลือก" style={{ height: 42 }} allowClear>
                {dataRoles.map((roleName) => (
                  <Select.Option key={roleName} value={roleName}>
                    {roleName}
                  </Select.Option>
                ))}
              </Select>
            </Form.Item>
          </Col>
          <Col span={12}>
            {selectedRole === 'Data User' && (
              <Form.Item
                name="dataOwnerName"
                label="กรณีเป็น Data User โปรดระบุชื่อ Data Owner"
                rules={[{ required: true, message: 'กรุณาระบุชื่อ Data Owner' }]}
              >
                <Input placeholder="กรุณาระบุ" style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            )}
          </Col>
        </Row>
      </div>

      <div style={{ marginTop: '40px', display: 'flex', justifyContent: 'flex-end', gap: '12px' }}>
        <Button type="default" onClick={handleDraftClick} loading={loading} style={{ height: 46, borderRadius: '8px', fontWeight: 600 }}>
          บันทึกเป็นแบบร่าง
        </Button>
        <Button type="primary" onClick={handleNextClick} loading={loading} style={{ backgroundColor: '#003399', height: 46, padding: '0 32px', borderRadius: '8px', fontWeight: 600 }}>
          {loading ? 'กำลังประมวลผล...' : 'ดำเนินการต่อ'} &rarr;
        </Button>
      </div>
    </Form>
  );
}