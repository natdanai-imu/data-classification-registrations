"use client";
import React, { useEffect, useState } from 'react';
// 1. เพิ่ม Cascader ในการ import
import { Form, Input, Checkbox, Select, Button, Row, Col, InputNumber, message, Cascader } from 'antd';
import { MiddleApi } from '@/services/middle.service';

// 2. เพิ่ม Interface สำหรับโครงสร้างแผนก (แบบเดียวกับ InboxPage)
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

interface DataStorageFormProps {
  dataId?: string;
  onNext: (values: any) => void;
  onBack: () => void;
  onSaveDraft: (values: any) => void;
  initialValues?: any;
  hasCopyValue?: string;
  documentTypeValue?: string;
  loading?: boolean;
}

export default function DataStorageForm({
  dataId,
  onNext,
  onBack,
  onSaveDraft,
  initialValues = {},
  hasCopyValue,
  documentTypeValue,
  loading = false
}: DataStorageFormProps) {
  const [form] = Form.useForm();

  const [systemOptions, setSystemOptions] = useState<{ label: string; value: string }[]>([]);
  const [loadingSystems, setLoadingSystems] = useState<boolean>(false);
  
  // 3. เพิ่ม State สำหรับเก็บข้อมูลโครงสร้างแผนก
  const [deptTreeOptions, setDeptTreeOptions] = useState<CascaderOption[]>([]);

  const isHardCopy = Form.useWatch('isHardCopy', form);
  const isElectronic = Form.useWatch('isElectronic', form);
  const isDepartmentChecked = Form.useWatch('isDepartmentChecked', form);
  const isSystemChecked = Form.useWatch('isSystemChecked', form);

  const checkHasCopy = hasCopyValue === 'Yes' || initialValues.hasCopy === 'Yes' || initialValues.hasCopies === 'Yes';

  // ฟังก์ชันแปลงข้อมูลแผนกให้อยู่ในรูปแบบของ CascaderOption
  const buildDepartmentTree = (nodes: DepartmentNode[]): CascaderOption[] => {
    if (!Array.isArray(nodes)) return [];
    return nodes.map(node => ({
      value: node?.departmentCode || '',
      label: node?.departmentNameTh || node?.departmentCode || '',
      children: node?.children?.length ? buildDepartmentTree(node.children) : undefined,
    }));
  };

  useEffect(() => {
    // ฟังก์ชันดึงข้อมูลแผนก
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
        message.error('ดึงข้อมูลหน่วยงานไม่สำเร็จ');
      }
    };

    const fetchSystems = async () => {
      setLoadingSystems(true);
      try {
        const res = await MiddleApi('/api/Master/systems', { method: 'GET' });
        const rawData = res?.data?.data ?? res?.data ?? res;

        if (Array.isArray(rawData)) {
          const options = rawData.map((item: any) => ({
            label: String(item), 
            value: String(item),
          }));
          setSystemOptions(options);
        }
      } catch (error) {
        console.error("Fetch Systems Error:", error);
        message.error('ดึงข้อมูลระบบไม่สำเร็จ');
      } finally {
        setLoadingSystems(false);
      }
    };

    fetchDepartments();
    fetchSystems();
  }, []);

  useEffect(() => {
    if (initialValues && Object.keys(initialValues).length > 0) {
      const dbSource = initialValues.SourceFrom || initialValues.sourceFrom || "";
      const hasSource = dbSource !== "" && dbSource !== "-";
      const cmdbList = initialValues.StorageSystemsCmdb || initialValues.storageSystemsCmdb;
      const isSystem = (Array.isArray(cmdbList) && cmdbList[0] !== "-") || (cmdbList && cmdbList !== "-");
      const dbHasHardCopy = initialValues.StorageLocationHardCopy || initialValues.storageLocationHardCopy;
      const dbHasElectronic = initialValues.StorageLocationElectronic || initialValues.storageLocationElectronic;
      const extractedCmdb = Array.isArray(cmdbList) ? cmdbList[0] : cmdbList;
      const hardCopyPeriod = initialValues.RetentionPeriodHardCopy ?? initialValues.retentionPeriodHardCopy;
      const electronicPeriod = initialValues.RetentionPeriodElectronic ?? initialValues.retentionPeriodElectronic;

      form.setFieldsValue({
        ...initialValues,
        methodObtained: initialValues.AcquisitionMethod || initialValues.acquisitionMethod || initialValues.methodObtained,
        isDepartmentChecked: !!(hasSource && !isSystem),
        // แปลงให้อยู่ในรูป Array สำหรับใช้งานกับ Cascader
        departmentName: hasSource && !isSystem ? [dbSource] : undefined,
        isSystemChecked: !!(hasSource && isSystem),
        systemCmdb: hasSource && isSystem ? extractedCmdb : undefined,
        isHardCopy: !!(dbHasHardCopy && dbHasHardCopy !== "-"),
        hardCopyLocation: dbHasHardCopy && dbHasHardCopy !== "-" ? dbHasHardCopy : "",
        isElectronic: !!(dbHasElectronic && dbHasElectronic !== "-"),
        electronicLocation: dbHasElectronic && dbHasElectronic !== "-" ? dbHasElectronic : "",
        hardCopyDuration: hardCopyPeriod && hardCopyPeriod !== 0 ? String(hardCopyPeriod) : "",
        electronicDuration: electronicPeriod && electronicPeriod !== 0 ? String(electronicPeriod) : "",
        electronicDatabaseSystem: extractedCmdb && extractedCmdb !== "-" ? extractedCmdb : undefined
      });
    }

    if (documentTypeValue) {
      form.setFieldsValue({
        isHardCopy: documentTypeValue === 'Hard Copy' || documentTypeValue === 'Both',
        isElectronic: documentTypeValue === 'Electronic' || documentTypeValue === 'Both'
      });
    }
  }, [initialValues, form, documentTypeValue]);

  const handleDepartmentChange = (e: any) => {
    const checked = e.target.checked;
    if (checked) {
      form.setFieldsValue({ isSystemChecked: false, systemCmdb: undefined });
    } else {
      form.setFieldsValue({ departmentName: undefined });
    }
  };

  const handleSystemChange = (e: any) => {
    const checked = e.target.checked;
    if (checked) {
      form.setFieldsValue({ isDepartmentChecked: false, departmentName: undefined });
    } else {
      form.setFieldsValue({ systemCmdb: undefined });
    }
  };

  const handleHardCopyChange = (e: any) => {
    if (!e.target.checked) {
      form.setFieldsValue({
        hardCopyMethod: undefined,
        hardCopyLocation: undefined,
        hardCopyCopyDetail: undefined,
        hardCopyDuration: undefined
      });
    }
  };

  const handleElectronicChange = (e: any) => {
    if (!e.target.checked) {
      form.setFieldsValue({
        electronicMethod: undefined,
        electronicLocation: undefined,
        electronicCopyDetail: undefined,
        electronicDatabaseSystem: undefined,
        electronicDuration: undefined
      });
    }
  };

  const getCleanedValues = (values: any) => {
    let finalSource = initialValues.sourceFrom || initialValues.SourceFrom || "";
    
    if (values.isDepartmentChecked && values.departmentName) {
      // 4. กรณี Cascader คืนค่าเป็น Array (เลือกเข้าไปหลาย level) ให้หยิบตัวท้ายสุดมาใช้
      if (Array.isArray(values.departmentName)) {
        finalSource = values.departmentName[values.departmentName.length - 1];
      } else {
        finalSource = values.departmentName;
      }
    } else if (values.isSystemChecked && values.systemCmdb) {
      finalSource = values.systemCmdb;
    }

    return {
      ...values,
      sourceFrom: finalSource
    };
  };

  const handleFinish = (values: any) => {
    const finalData = getCleanedValues(values);
    localStorage.setItem("TEMP_STEP2_sourceFrom", finalData.sourceFrom);
    onNext(finalData);
  };

  const handleDraftClick = () => {
    const currentValues = form.getFieldsValue();
    onSaveDraft(getCleanedValues(currentValues));
  };

  const handleNextClick = () => {
    const currentValues = form.getFieldsValue(); 
    localStorage.setItem("TEMP_STEP1_docName", currentValues.documentName || "");
    localStorage.setItem("TEMP_STEP1_docType", currentValues.documentType || "Both");
    onNext(getCleanedValues(currentValues));
  };

  return (
    <Form
      form={form}
      layout="vertical"
      onFinish={handleFinish}
      initialValues={{ isHardCopy: false, isElectronic: false, isDepartmentChecked: false, isSystemChecked: false, ...initialValues }}
      style={{
        background: '#fff',
        padding: '24px',
        borderRadius: '8px',
        boxShadow: '0 2px 8px rgba(0,0,0,0.05)',
        fontFamily: 'sans-serif'
      }}
    >
      <div style={{ border: '1px solid #e8e8e8', borderRadius: '8px', padding: '20px', marginBottom: '24px' }}>
        <h3 style={{ marginTop: 0, marginBottom: '20px', fontSize: '18px', fontWeight: 600, color: '#111' }}>
          การจัดทำข้อมูล
        </h3>
        
        <Form.Item name="methodObtained" label="ได้ข้อมูลมาโดยวิธีใด" rules={[{ required: true, message: 'กรุณาระบุวิธีที่ได้ข้อมูลมา' }]}>
          <Input.TextArea placeholder="กรุณาระบุ" rows={3} style={{ borderRadius: 6 }} />
        </Form.Item>

        <div style={{ marginBottom: '12px', fontWeight: 500, color: '#555' }}>
          กรณีเป็นผู้รับข้อมูล โปรดระบุว่าได้รับข้อมูลมาจากไหน
        </div>

        <Row gutter={[16, 16]}>
          <Col xs={24} sm={12}>
            <Form.Item name="isDepartmentChecked" valuePropName="checked" style={{ marginBottom: 8 }}>
              <Checkbox
                onChange={handleDepartmentChange}
                style={{
                  width: '100%',
                  padding: '10px 16px',
                  border: '1px solid #ccc',
                  borderRadius: '6px',
                  background: isDepartmentChecked ? '#f0f5ff' : '#fff'
                }}
              >
                แผนก
              </Checkbox>
            </Form.Item>
            {isDepartmentChecked && (
              <Form.Item name="departmentName" rules={[{ required: true, message: 'กรุณาระบุชื่อแผนก' }]}>
                {/* 5. เปลี่ยน Input เป็น Cascader เพื่อรองรับแผนกแบบ Tree */}
                <Cascader
                  options={deptTreeOptions}
                  placeholder="กรุณาระบุแผนก"
                  style={{ width: '100%', height: 42 }}
                  changeOnSelect
                  allowClear
                />
              </Form.Item>
            )}
          </Col>

          <Col xs={24} sm={12}>
            <Form.Item name="isSystemChecked" valuePropName="checked" style={{ marginBottom: 8 }}>
              <Checkbox
                onChange={handleSystemChange}
                style={{
                  width: '100%',
                  padding: '10px 16px',
                  border: '1px solid #ccc',
                  borderRadius: '6px',
                  background: isSystemChecked ? '#f0f5ff' : '#fff'
                }}
              >
                ระบบ
              </Checkbox>
            </Form.Item>
            {isSystemChecked && (
              <Form.Item name="systemCmdb" rules={[{ required: true, message: 'กรุณาเลือกระบบ' }]}>
                <Select 
                  placeholder="กรุณาเลือกระบบ" 
                  style={{ height: 42 }}
                  loading={loadingSystems}
                  options={systemOptions}
                  showSearch
                  filterOption={(input, option) =>
                    (option?.label ?? '').toString().toLowerCase().includes(input.toLowerCase())
                  }
                />
              </Form.Item>
            )}
          </Col>
        </Row>
      </div>

      <div style={{ border: '1px solid #e8e8e8', borderRadius: '8px', padding: '20px' }}>
        <h3 style={{ marginTop: 0, marginBottom: '20px', fontSize: '18px', fontWeight: 600, color: '#111' }}>
          การจัดเก็บข้อมูล
        </h3>
        <p style={{ fontWeight: 500, marginBottom: '16px', color: '#444' }}>วิธีการจัดเก็บต้นฉบับและสำเนา</p>

        <div style={{ border: '1px solid #ccc', borderRadius: '8px', padding: '16px', marginBottom: '20px', backgroundColor: isHardCopy ? '#fafafa' : '#fff' }}>
          <Form.Item name="isHardCopy" valuePropName="checked" style={{ marginBottom: 16 }}>
            <Checkbox onChange={handleHardCopyChange} style={{ fontWeight: 600 }}>
              Hard copy
            </Checkbox>
          </Form.Item>
          <Row gutter={[16, 16]}>
            <Col xs={24} sm={12} md={8}>
              <Form.Item name="hardCopyMethod" label="เอกสารข้อมูลถูกเก็บด้วยวิธีใด" rules={[{ required: isHardCopy, message: 'กรุณาระบุวิธีจัดเก็บ' }]}>
                <Input placeholder="กรุณาระบุ" disabled={!isHardCopy} style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} md={8}>
              <Form.Item name="hardCopyLocation" label="สถานที่จัดเก็บ" rules={[{ required: isHardCopy, message: 'กรุณาระบุสถานที่จัดเก็บ' }]}>
                <Input placeholder="กรุณาระบุ" disabled={!isHardCopy} style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} md={8}>
              <Form.Item name="hardCopyCopyDetail" label="กรณีทำสำเนา ระบุรายละเอียดจัดเก็บ">
                <Input placeholder="กรุณาระบุ" disabled={!isHardCopy || !checkHasCopy} style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            </Col>
          </Row>
        </div>

        <div style={{ border: '1px solid #ccc', borderRadius: '8px', padding: '16px', marginBottom: '24px', backgroundColor: isElectronic ? '#fafafa' : '#fff' }}>
          <Form.Item name="isElectronic" valuePropName="checked" style={{ marginBottom: 16 }}>
            <Checkbox onChange={handleElectronicChange} style={{ fontWeight: 600 }}>
              Electronic
            </Checkbox>
          </Form.Item>
          <Row gutter={[16, 16]}>
            <Col xs={24} sm={12} md={8}>
              <Form.Item name="electronicMethod" label="เอกสารข้อมูลถูกเก็บด้วยวิธีใด" rules={[{ required: isElectronic, message: 'กรุณาระบุวิธีจัดเก็บ' }]}>
                <Input placeholder="กรุณาระบุ" disabled={!isElectronic} style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} md={8}>
              <Form.Item name="electronicLocation" label="สถานที่จัดเก็บ" rules={[{ required: isElectronic, message: 'กรุณาระบุสถานที่จัดเก็บ' }]}>
                <Input placeholder="กรุณาระบุ" disabled={!isElectronic} style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12} md={8}>
              <Form.Item name="electronicCopyDetail" label="กรณีทำสำเนา ระบุรายละเอียดจัดเก็บ">
                <Input placeholder="กรุณาระบุ" disabled={!isElectronic || !checkHasCopy} style={{ height: 42, borderRadius: 6 }} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="electronicDatabaseSystem" label="ที่เก็บไว้ในระบบต่างๆ/Database (CMDB)" style={{ marginTop: 8 }}>
            <Select 
              placeholder="โปรดเลือกฐานข้อมูล" 
              disabled={!isElectronic} 
              style={{ height: 42 }}
              loading={loadingSystems}
              options={systemOptions}
              showSearch
              filterOption={(input, option) =>
                (option?.label ?? '').toString().toLowerCase().includes(input.toLowerCase())
              }
            />
          </Form.Item>
        </div>

        <p style={{ fontWeight: 500, marginBottom: '16px', color: '#333' }}>ระยะเวลาในการจัดเก็บ</p>
        <div style={{ border: '1px solid #e8e8e8', borderRadius: '8px', padding: '20px', marginBottom: '12px' }}>
          <Row gutter={[24, 16]}>
            <Col xs={24} sm={12}>
              <p style={{ fontWeight: 500, marginBottom: '12px', color: '#333' }}>Hard copy</p>
              <Form.Item name="hardCopyDuration" label="ระยะเวลาในการจัดเก็บ (ระบุจำนวนเดือน)" rules={[{ required: isHardCopy, message: 'กรุณาระบุระยะเวลา' }]}>
                <InputNumber
                  min={1}
                  placeholder="ตัวอย่าง: 365"
                  disabled={!isHardCopy}
                  style={{ width: '100%', height: 42, borderRadius: 6, display: 'flex', alignItems: 'center' }}
                />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <p style={{ fontWeight: 500, marginBottom: '12px', color: '#333' }}>Electronic</p>
              <Form.Item name="electronicDuration" label="ระยะเวลาในการจัดเก็บ (ระบุจำนวนเดือน)" rules={[{ required: isElectronic, message: 'กรุณาระบุระยะเวลา' }]}>
                <InputNumber
                  min={1}
                  placeholder="ตัวอย่าง: 365"
                  disabled={!isElectronic}
                  style={{ width: '100%', height: 42, borderRadius: 6, display: 'flex', alignItems: 'center' }}
                />
              </Form.Item>
            </Col>
          </Row>
        </div>
      </div>

      <div style={{ display: 'flex', flexWrap: 'wrap', gap: '12px', justifyContent: 'space-between', marginTop: '32px' }}>
        <Button
          type="default"
          onClick={onBack}
          disabled={loading}
          style={{ padding: '0 28px', height: 44, borderRadius: '6px', fontWeight: 600 }}
        >
          &larr; ย้อนกลับ
        </Button>
        <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
          <Button
            type="default"
            onClick={handleDraftClick}
            loading={loading}
            style={{ height: 44, borderRadius: '6px', fontWeight: 600 }}
          >
            บันทึกเป็นแบบร่าง
          </Button>
          <Button
            type="primary"
            onClick={handleNextClick}
            loading={loading}
            style={{ backgroundColor: '#003399', padding: '0 28px', height: 44, borderRadius: '6px', fontWeight: 600 }}
          >
            ดำเนินการต่อ &rarr;
          </Button>
        </div>
      </div>
    </Form>
  );
}