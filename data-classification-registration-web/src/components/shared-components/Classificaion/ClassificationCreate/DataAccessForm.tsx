// src/components/shared-components/Classificaion/ClassificationCreate/DataAccessForm.tsx

"use client";

import React, { useEffect, useState } from "react";
import { Form, Input, Select, Button, Row, Col, Cascader } from "antd";
import { MiddleApi } from "@/services/middle.service";

// ✅ 1. เพิ่ม Interface สำหรับโครงสร้างแผนก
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

interface DataAccessFormProps {
  dataId?: string;
  onNext: (values: any) => void;
  onBack: () => void;
  onSaveDraft: (values: any) => void;
  initialValues?: any;
  loading?: boolean;
}

export default function DataAccessForm({
  dataId,
  onNext,
  onBack,
  onSaveDraft,
  initialValues = {},
  loading = false,
}: DataAccessFormProps) {
  const [form] = Form.useForm();

  // State เก็บข้อมูล Standard Answers
  const [standardAnswers, setStandardAnswers] = useState<string[]>([]);
  const [loadingAnswers, setLoadingAnswers] = useState<boolean>(false);

  // ✅ 2. State เก็บข้อมูลแผนกสำหรับ Cascader
  const [deptTreeOptions, setDeptTreeOptions] = useState<CascaderOption[]>([]);
  const [loadingDept, setLoadingDept] = useState<boolean>(false);

  const isHardCopyActive = initialValues.isHardCopy === true;
  const isElectronicActive = initialValues.isElectronic === true;

  const externalDiscloseHardCopy = Form.useWatch("externalDiscloseHardCopy", form);
  const externalDiscloseElectronic = Form.useWatch("externalDiscloseElectronic", form);

  const isExternalFieldsRequired =
    externalDiscloseHardCopy === "Yes" || externalDiscloseElectronic === "Yes" || 
    externalDiscloseHardCopy === "ใช่" || externalDiscloseElectronic === "ใช่" || 
    externalDiscloseHardCopy === "Y" || externalDiscloseElectronic === "Y";

  // ฟังก์ชันแปลงข้อมูลแผนกให้อยู่ในรูปแบบของ CascaderOption
  const buildDepartmentTree = (nodes: DepartmentNode[]): CascaderOption[] => {
    if (!Array.isArray(nodes)) return [];
    return nodes.map(node => ({
      value: node?.departmentCode || node?.departmentNameTh || '',
      label: node?.departmentNameTh || node?.departmentCode || '',
      children: node?.children?.length ? buildDepartmentTree(node.children) : undefined,
    }));
  };

  // ดึงข้อมูล Standard Answers และ Departments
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
      } finally {
        setLoadingAnswers(false);
      }
    };

    const fetchDepartments = async () => {
      setLoadingDept(true);
      try {
        const res = await MiddleApi('/api/Master/departments', { method: 'GET' });
        const rawData = res?.data?.data ?? res?.data ?? res;
        if (Array.isArray(rawData)) {
          const tree = buildDepartmentTree(rawData);
          setDeptTreeOptions(tree);
        }
      } catch (error) {
        console.error("Fetch Departments Error:", error);
      } finally {
        setLoadingDept(false);
      }
    };

    fetchStandardAnswers();
    fetchDepartments();
  }, []);

  useEffect(() => {
    if (initialValues && Object.keys(initialValues).length > 0) {
      const rawAccessHC = initialValues.AccessMeasureHardCopy || initialValues.accessMeasureHardCopy || "";
      const [hcAccessWho, hcAccessTime] = rawAccessHC.includes("|")
        ? rawAccessHC.split("|").map((s: string) => s.trim())
        : ["", ""];

      const rawAccessEL = initialValues.AccessMeasureElectronic || initialValues.accessMeasureElectronic || "";
      const [elAccessWho, elAccessTime] = rawAccessEL.includes("|")
        ? rawAccessEL.split("|").map((s: string) => s.trim())
        : ["", ""];

      const rawForwardHC = initialValues.InternalForwardHardCopy || initialValues.internalForwardHardCopy || "";
      const [hcForwardWhether, hcForwardToWho] = rawForwardHC.includes("->")
        ? rawForwardHC.split("->").map((s: string) => s.trim())
        : ["", ""];

      const rawForwardEL = initialValues.InternalForwardElectronic || initialValues.internalForwardElectronic || "";
      const [elForwardWhether, elForwardToWho] = rawForwardEL.includes("->")
        ? rawForwardEL.split("->").map((s: string) => s.trim())
        : ["", ""];

      form.setFieldsValue({
        hardCopyAccessWho: isHardCopyActive ? (hcAccessWho !== "-" ? hcAccessWho : "") : "",
        hardCopyAccessTimeLimit: isHardCopyActive ? (hcAccessTime !== "-" ? hcAccessTime : "") : "",
        electronicAccessWho: isElectronicActive ? (elAccessWho !== "-" ? elAccessWho : "") : "",
        electronicAccessTimeLimit: isElectronicActive ? (elAccessTime !== "-" ? elAccessTime : "") : "",

        hardCopyForwardWhether: isHardCopyActive ? hcForwardWhether : "",
        // ✅ แปลงค่ากลับมาเป็น Array เพื่อให้ตรงกับโครงสร้าง Cascader
        hardCopyForwardToWho: isHardCopyActive && hcForwardToWho && hcForwardToWho !== "-" ? [hcForwardToWho] : undefined,
        
        electronicForwardWhether: isElectronicActive ? elForwardWhether : "",
        // ✅ แปลงค่ากลับมาเป็น Array เพื่อให้ตรงกับโครงสร้าง Cascader
        electronicForwardToWho: isElectronicActive && elForwardToWho && elForwardToWho !== "-" ? [elForwardToWho] : undefined,

        externalDiscloseHardCopy: initialValues.externalDiscloseHardCopy || undefined,
        externalDiscloseElectronic: initialValues.externalDiscloseElectronic || undefined,
        externalOrgName: initialValues.externalOrgName || "",
        externalPurpose: initialValues.externalPurpose || "",
        externalChannel: initialValues.externalChannel || "",
        externalSenderEmail: initialValues.externalSenderEmail || "",
      });
    }
  }, [initialValues, form, isHardCopyActive, isElectronicActive]);

  const getCleanedValues = (values: any) => {
    // ✅ 3. ดึงค่าตัวสุดท้ายจาก Array ของ Cascader กลับมาเป็น String
    let finalHcForward = values.hardCopyForwardToWho;
    if (Array.isArray(finalHcForward)) {
      finalHcForward = finalHcForward[finalHcForward.length - 1];
    }

    let finalElForward = values.electronicForwardToWho;
    if (Array.isArray(finalElForward)) {
      finalElForward = finalElForward[finalElForward.length - 1];
    }

    return {
      ...values,
      hardCopyForwardToWho: finalHcForward,
      electronicForwardToWho: finalElForward,
    };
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
    <div
      style={{
        backgroundColor: "#F4F6F9",
        minHeight: "100vh",
        padding: "40px 0",
        fontFamily: "sans-serif",
      }}
    >
      <div
        style={{
          maxWidth: "1100px",
          margin: "0 auto",
          backgroundColor: "#ffffff",
          borderRadius: "12px",
          padding: "40px",
        }}
      >
        <Form
          form={form}
          layout="vertical"
          onFinish={onNext}
          requiredMark={false}
        >
          <h2 style={{ margin: "0 0 24px 0", fontSize: "20px", color: "#333", fontWeight: 600 }}>
            การใช้งานข้อมูล
          </h2>

          <div style={{ border: "1px solid #e8e8e8", borderRadius: "8px", padding: "24px", marginBottom: "24px" }}>
            <h3 style={{ margin: "0 0 24px 0", fontSize: "16px", color: "#333", fontWeight: 600 }}>
              มาตรการการเข้าถึงข้อมูล
            </h3>

            <div style={{ border: "1px solid #e8e8e8", borderRadius: "8px", padding: "24px" }}>
              <div style={{ marginBottom: "24px" }}>
                <h4 style={{ fontSize: "16px", color: "#333", marginBottom: "6px" }}>
                  Hard copy
                </h4>
                <Row gutter={24}>
                  <Col span={12}>
                    <Form.Item
                      name="hardCopyAccessWho"
                      label={<span>ใครสามารถเข้าถึงข้อมูลนี้ได้ {isHardCopyActive && <span style={{ color: "#ff4d4f" }}>*</span>}</span>}
                      rules={[{ required: isHardCopyActive, message: "กรุณาระบุ" }]}
                    >
                      <Input
                        placeholder={isHardCopyActive ? "กรุณาระบุ" : "ไม่ได้เลือกจัดเก็บในรูปแบบนี้"}
                        disabled={!isHardCopyActive}
                        style={{ height: 42 }}
                      />
                    </Form.Item>
                  </Col>
                  <Col span={12}>
                    <Form.Item
                      name="hardCopyAccessTimeLimit"
                      label={<span>มีจำกัดระยะเวลาการให้เข้าถึงหรือไม่ {isHardCopyActive && <span style={{ color: "#ff4d4f" }}>*</span>}</span>}
                      rules={[{ required: isHardCopyActive, message: "กรุณาระบุเป็นจำนวนเดือน" }]}
                    >
                      <Input
                        placeholder={isHardCopyActive ? "กรุณาระบุเป็นจำนวนเดือน" : "ไม่ได้เลือกจัดเก็บในรูปแบบนี้"}
                        disabled={!isHardCopyActive}
                        style={{ height: 42 }}
                      />
                    </Form.Item>
                  </Col>
                </Row>
              </div>

              <div>
                <h4 style={{ fontSize: "16px", color: "#333", marginBottom: "6px" }}>
                  Electronic
                </h4>
                <Row gutter={24}>
                  <Col span={12}>
                    <Form.Item
                      name="electronicAccessWho"
                      label={<span>ใครสามารถเข้าถึงข้อมูลนี้ได้ {isElectronicActive && <span style={{ color: "#ff4d4f" }}>*</span>}</span>}
                      rules={[{ required: isElectronicActive, message: "กรุณาระบุ" }]}
                    >
                      <Input
                        placeholder={isElectronicActive ? "กรุณาระบุ" : "ไม่ได้เลือกจัดเก็บในรูปแบบนี้"}
                        disabled={!isElectronicActive}
                        style={{ height: 42 }}
                      />
                    </Form.Item>
                  </Col>
                  <Col span={12}>
                    <Form.Item
                      name="electronicAccessTimeLimit"
                      label={<span>มีจำกัดระยะเวลาการให้เข้าถึงหรือไม่ {isElectronicActive && <span style={{ color: "#ff4d4f" }}>*</span>}</span>}
                      rules={[{ required: isElectronicActive, message: "กรุณาระบุเป็นจำนวนเดือน" }]}
                    >
                      <Input
                        placeholder={isElectronicActive ? "กรุณาระบุเป็นจำนวนเดือน" : "ไม่ได้เลือกจัดเก็บในรูปแบบนี้"}
                        disabled={!isElectronicActive}
                        style={{ height: 42 }}
                      />
                    </Form.Item>
                  </Col>
                </Row>
              </div>
            </div>

            <h3 style={{ margin: "24px 0 24px 0", fontSize: "16px", color: "#333", fontWeight: 600 }}>
              การส่งต่อข้อมูลภายในองค์กร
            </h3>

            <div style={{ border: "1px solid #e8e8e8", borderRadius: "8px", padding: "24px" }}>
              <div style={{ marginBottom: "24px" }}>
                <h4 style={{ margin: "0 0 8px 0", fontSize: "14px", color: "#555", fontWeight: 600 }}>
                  Hard copy
                </h4>
                <Row gutter={24}>
                  <Col span={8}>
                    <Form.Item
                      name="hardCopyForwardWhether"
                      label={
                        <span style={{ display: "block", lineHeight: "1.2", minHeight: "36px" }}>
                          มีการส่งต่อข้อมูลหรือไม่
                          <span style={{ display: "block", fontSize: "11px", color: "#bfbfbf", fontWeight: "normal", marginTop: "2px" }}>
                            (หากมีการส่งข้อมูลให้กรอกช่องถัดไป)
                          </span>
                        </span>
                      }
                    >
                      <Input placeholder="กรุณาระบุ" disabled={!isHardCopyActive} style={{ height: 42, borderRadius: 6 }} />
                    </Form.Item>
                  </Col>
                  <Col span={8}>
                    <Form.Item
                      name="hardCopyForwardToWho"
                      label={<span style={{ minHeight: "36px", display: "flex", alignItems: "flex-end", paddingBottom: "2px" }}>เอกสารไปหาใคร/แผนกไหน</span>}
                    >
                      {/* ✅ 4. ใช้ Cascader แบบเดียวกับ DataStorageForm */}
                      <Cascader
                        options={deptTreeOptions}
                        placeholder="กรุณาระบุแผนก"
                        disabled={!isHardCopyActive}
                        style={{ width: '100%', height: 42 }}
                        changeOnSelect
                        allowClear
                      />
                    </Form.Item>
                  </Col>
                  <Col span={8}>
                    <Form.Item
                      name="hardCopyForwardMethod"
                      label={<span style={{ minHeight: "36px", display: "flex", alignItems: "flex-end", paddingBottom: "2px" }}>ส่งด้วยวิธีใด</span>}
                    >
                      <Input placeholder="กรุณาระบุ" disabled={!isHardCopyActive} style={{ height: 42, borderRadius: 6 }} />
                    </Form.Item>
                  </Col>
                </Row>
              </div>

              <div>
                <h4 style={{ margin: "0 0 8px 0", fontSize: "14px", color: "#555", fontWeight: 600 }}>
                  Electronic
                </h4>
                <Row gutter={24}>
                  <Col span={8}>
                    <Form.Item
                      name="electronicForwardWhether"
                      label={
                        <span style={{ display: "block", lineHeight: "1.2", minHeight: "36px" }}>
                          มีการส่งต่อข้อมูลหรือไม่
                          <span style={{ display: "block", fontSize: "11px", color: "#bfbfbf", fontWeight: "normal", marginTop: "2px" }}>
                            (หากมีการส่งข้อมูลให้กรอกช่องถัดไป)
                          </span>
                        </span>
                      }
                    >
                      <Input placeholder="กรุณาระบุ" disabled={!isElectronicActive} style={{ height: 42, borderRadius: 6 }} />
                    </Form.Item>
                  </Col>
                  <Col span={8}>
                    <Form.Item
                      name="electronicForwardToWho"
                      label={<span style={{ minHeight: "36px", display: "flex", alignItems: "flex-end", paddingBottom: "2px" }}>เอกสารไปหาใคร/แผนกไหน</span>}
                    >
                      {/* ✅ 4. ใช้ Cascader แบบเดียวกับ DataStorageForm */}
                      <Cascader
                        options={deptTreeOptions}
                        placeholder="กรุณาระบุแผนก"
                        disabled={!isElectronicActive}
                        style={{ width: '100%', height: 42 }}
                        changeOnSelect
                        allowClear
                      />
                    </Form.Item>
                  </Col>
                  <Col span={8}>
                    <Form.Item
                      name="electronicForwardMethod"
                      label={<span style={{ minHeight: "36px", display: "flex", alignItems: "flex-end", paddingBottom: "2px" }}>ส่งด้วยวิธีใด</span>}
                    >
                      <Input placeholder="กรุณาระบุ" disabled={!isElectronicActive} style={{ height: 42, borderRadius: 6 }} />
                    </Form.Item>
                  </Col>
                </Row>
              </div>
            </div>
          </div>

          <div style={{ border: "1px solid #e8e8e8", borderRadius: "8px", padding: "24px", marginBottom: "24px" }}>
            <h3>การเปิดเผยข้อมูลให้หน่วยงาน/บุคคลภายนอก</h3>
            <div style={{ border: "1px solid #e8e8e8", borderRadius: "8px", padding: "24px", marginBottom: "24px" }}>
              <p>มีการเปิดเผยข้อมูลสู่ภายนอกองค์กรหรือไม่</p>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="externalDiscloseHardCopy" label="Hard copy">
                    <Select placeholder="โปรดเลือก" disabled={!isHardCopyActive} loading={loadingAnswers} allowClear style={{ height: 42 }}>
                      <Select.Option value="">โปรดเลือก</Select.Option>
                      {standardAnswers.map((answer) => (
                        <Select.Option key={answer} value={answer}>{answer}</Select.Option>
                      ))}
                    </Select>
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="externalDiscloseElectronic" label="Electronic">
                    <Select placeholder="โปรดเลือก" disabled={!isElectronicActive} loading={loadingAnswers} allowClear style={{ height: 42 }}>
                      <Select.Option value="">โปรดเลือก</Select.Option>
                      {standardAnswers.map((answer) => (
                        <Select.Option key={answer} value={answer}>{answer}</Select.Option>
                      ))}
                    </Select>
                  </Form.Item>
                </Col>
              </Row>
            </div>

            <h4>หน่วยงานภายนอก/บุคคลภายนอกที่เปิดเผย</h4>
            <div style={{ border: "1px solid #e8e8e8", borderRadius: "8px", padding: "24px" }}>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item
                    name="externalOrgName"
                    label={
                      <span>
                        ชื่อหน่วยงานภายนอกหรือชื่อบุคคลภายนอก{" "}
                        {isExternalFieldsRequired && <span style={{ color: "#ff4d4f" }}>*</span>}
                        <div style={{ color: "#bfbfbf", fontSize: "12px", marginTop: 4 }}>กรณีส่งทางอีเมล โปรดระบุอีเมลปลายทางด้วย</div>
                      </span>
                    }
                    rules={[{ required: isExternalFieldsRequired, message: "กรุณาระบุ" }]}
                  >
                    <Input placeholder="กรุณาระบุ" disabled={!isExternalFieldsRequired} style={{ height: 42 }} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item
                    name="externalPurpose"
                    label={<span style={{ minHeight: "54px", display: "flex", alignItems: "flex-end", paddingBottom: "2px" }}>วัตถุประสงค์ในการเปิดเผย</span>}
                  >
                    <Input placeholder="กรุณาระบุ" disabled={!isExternalFieldsRequired} style={{ height: 42 }} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24} style={{ marginTop: 12 }}>
                <Col span={12}>
                  <Form.Item
                    name="externalChannel"
                    label={<span>เปิดเผยโดยผ่านช่องทางใด {isExternalFieldsRequired && <span style={{ color: "#ff4d4f" }}>*</span>}</span>}
                    rules={[{ required: isExternalFieldsRequired, message: "กรุณาระบุ" }]}
                  >
                    <Input placeholder="กรุณาระบุ" disabled={!isExternalFieldsRequired} style={{ height: 42 }} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item
                    name="externalSenderEmail"
                    label={<span>กรณีเปิดเผยผ่านช่องทาง Email โปรดระบุ Email ผู้ส่ง {isExternalFieldsRequired && <span style={{ color: "#ff4d4f" }}>*</span>}</span>}
                    rules={[{ required: isExternalFieldsRequired, type: "email", message: "อีเมลไม่ถูกต้อง" }]}
                  >
                    <Input placeholder="กรุณาระบุ" disabled={!isExternalFieldsRequired} style={{ height: 42 }} />
                  </Form.Item>
                </Col>
              </Row>
            </div>
          </div>

          <div style={{ display: "flex", justifyContent: "space-between", marginTop: "32px" }}>
            <Button type="default" onClick={onBack} disabled={loading} style={{ borderRadius: "12px", height: 44 }}>
              &larr; ย้อนกลับ
            </Button>
            <div style={{ display: "flex", gap: "12px" }}>
              <Button type="default" onClick={handleDraftClick} loading={loading} style={{ borderRadius: "12px", height: 44 }}>
                บันทึกเป็นแบบร่าง
              </Button>
              <Button type="primary" onClick={handleNextClick} loading={loading} style={{ backgroundColor: "#003399", borderRadius: "12px", height: 44 }}>
                ดำเนินการต่อ &rarr;
              </Button>
            </div>
          </div>
        </Form>
      </div>
    </div>
  );
}