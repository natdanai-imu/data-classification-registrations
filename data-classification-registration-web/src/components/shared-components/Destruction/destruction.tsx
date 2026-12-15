"use client";
import React, { useEffect, useState } from 'react';
import { Form, Input, Select, Button, DatePicker, Upload, Row, Col, message, Spin, Space } from 'antd';
import { LeftOutlined, UploadOutlined, CheckCircleOutlined } from '@ant-design/icons';
import StatusBadge, { DestructionStatusBadge } from '@/components/shared-components/StatusBadge';
import dayjs from 'dayjs';
import ConfirmUploadPopup from '@/components/shared-components/confirmpopup/ConfirmUploadPopup';
import { MiddleApi } from '@/services/middle.service';

interface DestructionEvidenceFormProps {
  recordData?: {
    key: string;
    sequence?: number;
    department?: string;
    docName?: string;
    docType?: string;
    status?: string;
    validateStatus?: string;
    docTypeElectronic?: string;
    docTypeHardCopy?: string;
    destructionPeriodElecMonths?: string;
    destructionPeriodHardMonths?: string;
  };
  onBack: () => void;
}

interface EvidenceFilePayload {
  fileName: string;
  base64Content: string;
  mimeType: string;
  fileSize: number;
}

export default function DestructionEvidenceForm({ recordData, onBack }: DestructionEvidenceFormProps) {
  console.log("DestructionEvidenceForm - recordData:", recordData);

  const [form] = Form.useForm();

  const [loading, setLoading] = useState<boolean>(false);
  const [isUploading, setIsUploading] = useState<boolean>(false);
  const [fileList, setFileList] = useState<any[]>([]);
  const [uploadedFilesData, setUploadedFilesData] = useState<EvidenceFilePayload[]>([]);

  const [scheduleStatus, setScheduleStatus] = useState<string>(recordData?.status || '');
  const [validateStatus, setValidateStatus] = useState<string>(recordData?.validateStatus || '');

  const [isConfirmModalOpen, setIsConfirmModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [formValues, setFormValues] = useState<any>(null);
  const [standardAnswers, setStandardAnswers] = useState<string[]>([]);
  const [loadingAnswers, setLoadingAnswers] = useState<boolean>(false);

  useEffect(() => {
    const fetchStandardAnswers = async () => {
      setLoadingAnswers(true);
      try {
        const res = await MiddleApi('/api/Master/standard-answers', { method: 'GET' });
        const rawData = res?.data?.data ?? res?.data ?? res;

        if (Array.isArray(rawData)) {
          setStandardAnswers(rawData);
        }
      } catch (error) {
        console.error("Fetch Standard Answers Error:", error);
        message.error('ดึงข้อมูลตัวเลือกการดำเนินการไม่สำเร็จ');
      } finally {
        setLoadingAnswers(false);
      }
    };

    fetchStandardAnswers();
  }, []);

  const checkIsEditable = (): boolean => {
    const vStatus = validateStatus.trim().toLowerCase();
    const sStatus = scheduleStatus.trim().toLowerCase();

    if (
      vStatus === 'ds01' ||
      vStatus === 'ds02' ||
      vStatus === 'destroyed' ||
      vStatus === 'rejected' ||
      sStatus === 'rejected'
    ) {
      return false;
    }

    if (vStatus === 'ds03' || vStatus === 'ds04') {
      return true;
    }

    if (sStatus === 'expired' || sStatus === 'overdue') {
      return true;
    }

    return false;
  };

  const isEditable = checkIsEditable();

  const disabledFieldStyle = {
    height: 40,
    backgroundColor: '#fafafa',
    color: '#555',
    borderRadius: 6
  };

  useEffect(() => {
    const fetchScheduleData = async () => {
      const id = recordData?.key;
      if (!id) return;

      setLoading(true);
      try {
        // แก้ไขให้รับเป็น id
        const response = await fetch(`/api/Destruction/schedule/${id}`);
        if (!response.ok) throw new Error('ไม่สามารถดึงข้อมูลจาก API ได้');

        const result = await response.json();
        const data = result.data?.data || {};

        console.log("fetchScheduleData - ข้อมูลข้างใน data:", data);

        if (data.status) setScheduleStatus(data.status);
        if (data.validateStatus) setValidateStatus(data.validateStatus);

        const rawDocType = data.documentType || recordData?.docType || '';
        const isBoth = rawDocType.toLowerCase() === 'both';

        form.setFieldsValue({
          lineManager: data.lineManager,
          department: data.department || recordData?.department || '',
          sequenceCode: data.sequenceCode || `REG-${String(recordData?.key || '').padStart(4, '0')}`,
          docName: data.documentName || recordData?.docName || '',
          destructionCycle: data.destructionCycle || 'รอบทำลายประจำปี 2026',

          docTypeElectronic: isBoth ? 'Electronic' : (data.docTypeElectronic || rawDocType),
          docTypeHardCopy: isBoth ? 'Hard copy' : (data.docTypeHardCopy || rawDocType),

          destructionPeriodElecMonths: data.destructionPeriodElecMonths || '',
          isExecuted: data.isExecuted,
          destructionPeriodHardMonths: data.destructionPeriodHardMonths || '',
          actionStatus: data.actionStatus || data.status || undefined,
          destructionDate: data.destructionDate ? dayjs(data.destructionDate) : undefined,
          itemCount: data.recordCount || '',
          destroyMethod: data.destructionMethod || '',
          operatorName: data.makerName || '',
          inspectorName: data.checkerName || '',
          headName: data.buHeadName || '',
          remark: data.remark || ''
        });
      } catch (error) {
        console.error("fetchScheduleData - Error:", error);
        message.error("ไม่สามารถโหลดข้อมูลรายละเอียดได้");
      } finally {
        setLoading(false);
      }
    };

    fetchScheduleData();
  }, [recordData, form]);

  const convertFileToBase64 = (file: File): Promise<string> => {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.readAsDataURL(file);
      reader.onload = () => {
        const base64String = (reader.result as string).split(',')[1];
        resolve(base64String);
      };
      reader.onerror = (error) => {
        reject(error);
      };
    });
  };

  const handleUploadFile = async () => {
    if (!isEditable || !recordData?.key) return;

    if (fileList.length === 0) {
      message.warning("กรุณาเลือกไฟล์ก่อนทำการอัปโหลด");
      return;
    }

    if (fileList.length > 5) {
      message.error("สามารถอัปโหลดไฟล์หลักฐานได้สูงสุดไม่เกิน 5 ไฟล์");
      return;
    }

    setIsUploading(true);
    try {
      const formData = new FormData();
      
      formData.append('Id', String(recordData.key));
      formData.append('DestructionMethod', form.getFieldValue('destroyMethod') || "");
      formData.append('UpdatedBy', form.getFieldValue('operatorName') || "System");

      fileList.forEach((fileItem) => {
        const targetFile = fileItem.originFileObj || fileItem;
        formData.append('Files', targetFile);
      });

      const uploadRes = await fetch('/api/Evidence/upload', {
        method: 'POST',
        body: formData, 
      });

      if (!uploadRes.ok) {
        const errorData = await uploadRes.json().catch(() => ({}));
        throw new Error(errorData.message || 'อัปโหลดไฟล์ไม่สำเร็จ');
      }
      message.success(`อัปโหลดไฟล์หลักฐานสำเร็จ (${fileList.length} ไฟล์)`);

      const newUploadedFiles = await Promise.all(
        fileList.map(async (item) => {
          const targetFile = item.originFileObj || item;
          const base64String = await convertFileToBase64(targetFile);
          return {
            fileName: targetFile.name,
            base64Content: base64String,
            mimeType: targetFile.type,
            fileSize: targetFile.size,
          };
        })
      );

      setUploadedFilesData(newUploadedFiles);

    } catch (error: any) {
      message.error(error.message || "เกิดข้อผิดพลาดในการอัปโหลดไฟล์");
    } finally {
      setIsUploading(false);
    }
  };

  const handleFinish = (values: any) => {
    if (!isEditable || !recordData?.key) return;

    if (fileList.length > 0 && uploadedFilesData.length === 0) {
      message.warning("คุณได้เลือกไฟล์ไว้ กรุณากดปุ่ม 'อัปโหลดไฟล์หลักฐาน' ก่อนส่งข้อมูล");
      return;
    }
    setFormValues(values);
    setIsConfirmModalOpen(true);
  };

  const handleConfirmUpload = async () => {
    const id = recordData?.key;
    if (!id) return;

    setIsSubmitting(true);
    setLoading(true);

    try {
      const currentFormValues = form.getFieldsValue();
      const selectedActionStatus = formValues.actionStatus;
      const mappedIsExecuted = selectedActionStatus === "ทำลายสำเร็จ" ? "Yes" : "No";

      const payload = {
        id: id,
        registrationId: id,
        status: selectedActionStatus === "ทำลายสำเร็จ" ? "Success" : "Pending",
        validateStatus: "DS01",
        createdAt: new Date().toISOString(),
        updatedAt: new Date().toISOString(),
        documentName: currentFormValues.docName || "",
        documentType: currentFormValues.docType || "",
        ropaId: "",
        makerCode: "",
        department: currentFormValues.department || "",
        lineManager: "",
        destructionCycleHardCopy: currentFormValues.destructionCycleHardCopy || "",
        destructionPeriodElecMonths: currentFormValues.destructionPeriodElecMonths || "",
        destructionPeriodHardMonths: currentFormValues.destructionPeriodHardMonths || "",
        actionStatus: selectedActionStatus,
        isExecuted: mappedIsExecuted,
        destructionDate: formValues.destructionDate ? formValues.destructionDate.toISOString() : null,
        recordCount: formValues.itemCount || "",
        destructionMethod: formValues.destroyMethod || "",
        makerName: formValues.operatorName || "",
        checkerName: formValues.inspectorName || "",
        buHeadName: formValues.headName || "",
        remark: formValues.remark || "",
        evidenceFiles: uploadedFilesData
      };

      // แก้ไขให้รับเป็น id
      const submitRes = await fetch(`/api/Destruction/submit-destruction/${id}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (!submitRes.ok) {
        throw new Error('ไม่สามารถบันทึกข้อมูลการทำลายได้');
      }

      message.success("ส่งหลักฐานและบันทึกข้อมูลการทำลายสำเร็จ");
      setIsConfirmModalOpen(false);
      if (onBack) onBack();
    } catch (error) {
      message.error("เกิดข้อผิดพลาดในการเชื่อมต่อ API ยืนยันข้อมูล กรุณาลองใหม่อีกครั้ง");
    } finally {
      setIsSubmitting(false);
      setLoading(false);
    }
  };

  return (
    <Spin spinning={loading} description="กำลังดำเนินการ...">
      <div style={{ backgroundColor: '#f4f6f9', minHeight: '100vh', padding: '32px', fontFamily: 'sans-serif' }}>
        <div style={{ maxWidth: '1100px', margin: '0 auto' }}>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: '24px', position: 'relative' }}>

            <Button
              type="link"
              icon={<LeftOutlined />}
              onClick={onBack}
              style={{ border: '1px solid #1890ff', borderRadius: '4px', height: '36px', display: 'flex', alignItems: 'center', fontWeight: 500 }}
            >
              ออกจากหน้านี้
            </Button>

            <h1 style={{ position: 'absolute', left: '50%', transform: 'translateX(-50%)', margin: 0, fontSize: '22px', fontWeight: 'bold', color: '#333' }}>
              การทำลายข้อมูล
            </h1>

            <div>
              <DestructionStatusBadge statusKey={validateStatus || recordData?.validateStatus} />
            </div>
          </div>

          <Form form={form} layout="vertical" onFinish={handleFinish}>

            <div style={{ backgroundColor: '#ffffff', borderRadius: '8px', border: '1px solid #e8e8e8', padding: '24px', marginBottom: '24px' }}>
              <Row gutter={24}>
                <Col span={12}><Form.Item name="lineManager" label="สายงาน"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
                <Col span={12}><Form.Item name="department" label="หน่วยงาน"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}><Form.Item name="sequenceCode" label="รหัสทะเบียนข้อมูล"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
                <Col span={12}><Form.Item name="docName" label="ชื่อเอกสารข้อมูล"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}><Form.Item name="docTypeElectronic" label="ประเภทเอกสารข้อมูล (Electronic)"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
                <Col span={12}><Form.Item name="destructionPeriodElecMonths" label="รอบการทำลายข้อมูล (Electronic)"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}><Form.Item name="docTypeHardCopy" label="ประเภทเอกสารข้อมูล (Hard copy)"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
                <Col span={12}><Form.Item name="destructionPeriodHardMonths" label="รอบการทำลายข้อมูล (Hard copy)"><Input disabled style={{ height: 40, backgroundColor: '#fafafa' }} /></Form.Item></Col>
              </Row>
            </div>

            <div style={{ backgroundColor: '#ffffff', borderRadius: '8px', border: '1px solid #e8e8e8', padding: '24px', marginBottom: '24px' }}>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="isExecuted" label="ดำเนินการ" rules={isEditable ? [{ required: true, message: 'กรุณาเลือกสถานะ' }] : []}>
                    <Select
                      placeholder="โปรดเลือก"
                      disabled={!isEditable}
                      loading={loadingAnswers}
                      style={{ height: 40 }}
                      allowClear
                    >
                      {standardAnswers.map((answer) => (
                        <Select.Option key={answer} value={answer}>
                          {answer}
                        </Select.Option>
                      ))}
                    </Select>
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="destructionDate" label="วันที่ทำลาย" rules={isEditable ? [{ required: true, message: 'กรุณาเลือกวันที่' }] : []}>
                    <DatePicker placeholder="โปรดเลือก" disabled={!isEditable} style={{ width: '100%', height: 40 }} format="DD/MM/YYYY" />
                  </Form.Item>
                </Col>
              </Row>

              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="itemCount" label="จำนวนรายการข้อมูล" rules={isEditable ? [{ required: true, message: 'กรุณาระบุจำนวน' }] : []}>
                    <Input placeholder={isEditable ? "กรุณาระบุ" : "-"} disabled={!isEditable} style={disabledFieldStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="destroyMethod" label="ระบุวิธีทำลาย" rules={isEditable ? [{ required: true, message: 'กรุณาระบุวิธีทำลาย' }] : []}>
                    <Input placeholder={isEditable ? "กรุณาระบุ" : "-"} disabled={!isEditable} style={disabledFieldStyle} />
                  </Form.Item>
                </Col>
              </Row>

              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="operatorName" label="ชื่อผู้ดำเนินการ" rules={isEditable ? [{ required: true, message: 'กรุณาระบุชื่อผู้ดำเนินการ' }] : []}>
                    <Input placeholder={isEditable ? "กรุณาระบุ" : "-"} disabled={!isEditable} style={disabledFieldStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="inspectorName" label="ชื่อผู้ตรวจสอบ" rules={isEditable ? [{ required: true, message: 'กรุณาระบุชื่อผู้ตรวจสอบ' }] : []}>
                    <Input placeholder={isEditable ? "กรุณาระบุ" : "-"} disabled={!isEditable} style={disabledFieldStyle} />
                  </Form.Item>
                </Col>
              </Row>

              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="headName" label="ชื่อหัวหน้าหน่วยงาน" rules={isEditable ? [{ required: true, message: 'กรุณาระบุชื่อหัวหน้า' }] : []}>
                    <Input placeholder={isEditable ? "กรุณาระบุ" : "-"} disabled={!isEditable} style={disabledFieldStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="remark" label="หมายเหตุ" style={{ marginBottom: 0 }}>
                    <Input placeholder={isEditable ? "กรุณาระบุ" : "-"} disabled={!isEditable} style={disabledFieldStyle} />
                  </Form.Item>
                </Col>
              </Row>

              {isEditable && (
                <div style={{ marginTop: '24px' }}>
                  <span style={{ display: 'block', marginBottom: '8px', fontSize: '14px', fontWeight: 500, color: '#333' }}>
                    หลักฐานการทำลาย <span style={{ color: '#888', fontSize: '13px', fontWeight: 'normal' }}>(แนบได้สูงสุด 5 ไฟล์)</span>
                  </span>
                  <div style={{ border: '1px dashed #d9d9d9', backgroundColor: '#fafafa', borderRadius: '8px', padding: '32px', textAlign: 'center' }}>
                    <Upload.Dragger
                      accept=".png,.jpg,.pdf,.xlsx,.xls"
                      multiple={true}
                      maxCount={5}
                      fileList={fileList}
                      beforeUpload={(file) => {
                        if (fileList.length >= 5) {
                          message.error('สามารถเลือกไฟล์ได้สูงสุดไม่เกิน 5 ไฟล์');
                          return Upload.LIST_IGNORE;
                        }
                        setFileList((prev) => [...prev, file]);
                        setUploadedFilesData([]);
                        return false;
                      }}
                      onRemove={(file) => {
                        setFileList((prev) => prev.filter((item) => item.uid !== file.uid));
                        setUploadedFilesData([]);
                      }}
                    >
                      <p style={{ fontSize: '24px', color: '#1890ff', margin: 0 }}><UploadOutlined /></p>
                      <Button size="small" style={{ marginTop: '12px', marginBottom: '8px' }}>Choose Files</Button>
                      <p style={{ fontSize: '12px', color: '#bfbfbf', margin: 0 }}>รองรับไฟล์แนบรูปภาพ, PDF, Word และ Excel (สูงสุด 5 ไฟล์)</p>
                    </Upload.Dragger>

                    <div style={{ marginTop: '16px' }}>
                      {fileList.length > 0 && uploadedFilesData.length === 0 && (
                        <Button
                          type="default"
                          loading={isUploading}
                          onClick={handleUploadFile}
                          style={{ borderColor: '#1890ff', color: '#1890ff' }}
                        >
                          อัปโหลดไฟล์หลักฐาน ({fileList.length} ไฟล์)
                        </Button>
                      )}
                      {uploadedFilesData.length > 0 && (
                        <Space style={{ color: '#52c41a', fontWeight: 'bold' }}>
                          <CheckCircleOutlined /> อัปโหลดไฟล์เรียบร้อยแล้ว ({uploadedFilesData.length} ไฟล์)
                        </Space>
                      )}
                    </div>
                  </div>
                </div>
              )}
            </div>

            {isEditable && (
              <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: '24px' }}>
                <Button
                  type="primary"
                  htmlType="submit"
                  disabled={fileList.length > 0 && uploadedFilesData.length === 0}
                  style={{ backgroundColor: '#003399', borderColor: '#003399', height: 42, padding: '0 32px', borderRadius: '6px', fontWeight: 600, display: 'flex', alignItems: 'center', gap: 8 }}
                >
                  ส่งหลักฐาน &rarr;
                </Button>
              </div>
            )}

          </Form>
        </div>
        <ConfirmUploadPopup
          open={isConfirmModalOpen}
          onCancel={() => setIsConfirmModalOpen(false)}
          onConfirm={handleConfirmUpload}
          isLoading={isSubmitting}
        />
      </div>
    </Spin>
  );
}