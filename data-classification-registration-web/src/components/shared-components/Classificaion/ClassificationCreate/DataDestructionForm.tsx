// src/components/shared-components/Classificaion/ClassificationCreate/DataDestructionForm.tsx

"use client";

import React, { useEffect, useState } from "react";

import { Form, Input, Button, Row, Col, Modal } from "antd";

import SuccessModal from "@/components/shared-components/success-modal/SuccessModal";

import ConfirmSaveModal from "@/components/shared-components/confirmpopup/ConfirmSaveModal";

interface DataDestructionFormProps {
  dataId?: string;

  onSubmit: (finalStepValues: any) => Promise<void> | void;

  onSaveDraft: (finalStepValues: any) => Promise<void> | void;

  onBack: () => void;

  initialValues?: any;

  loading?: boolean;
}

export default function DataDestructionForm({
  onSubmit,

  onSaveDraft,

  onBack,

  dataId,

  initialValues = {},

  loading = false,
}: DataDestructionFormProps) {
  const [form] = Form.useForm();

  const [showSuccess, setShowSuccess] = useState<boolean>(false);

  const [isConfirmVisible, setIsConfirmVisible] = useState<boolean>(false);

  const [pendingValues, setPendingValues] = useState<any>(null);

  const isHardCopyStored =
    initialValues.isHardCopy === true ||
    (initialValues.StorageLocationHardCopy &&
      initialValues.StorageLocationHardCopy !== "-") ||
    (initialValues.storageLocationHardCopy &&
      initialValues.storageLocationHardCopy !== "-");

  const isElectronicStored =
    initialValues.isElectronic === true ||
    (initialValues.StorageLocationElectronic &&
      initialValues.StorageLocationElectronic !== "-") ||
    (initialValues.storageLocationElectronic &&
      initialValues.storageLocationElectronic !== "-");

  useEffect(() => {
    if (initialValues && Object.keys(initialValues).length > 0) {
      form.setFieldsValue({
        hardCopyDestroyMethod:
          initialValues.DestructionMethodHardCopy ||
          initialValues.hardCopyDestroyMethod ||
          "",

        electronicDestroyMethod:
          initialValues.DestructionMethodElectronic ||
          initialValues.electronicDestroyMethod ||
          "",

        hardCopyDestroyCycle:
          initialValues.DestructionPeriodHardMonths ||
          initialValues.destructionPeriodHardMonths ||
          initialValues.DestructionCycleHardCopy ||
          initialValues.hardCopyDestroyCycle ||
          "",

        electronicDestroyCycle:
          initialValues.DestructionPeriodElecMonths ||
          initialValues.destructionPeriodElecMonths ||
          initialValues.DestructionCycleElectronic ||
          initialValues.electronicDestroyCycle ||
          "",
      });
    }
  }, [initialValues, form]);

  const getCleanedValues = (values: any) => {
    return {
      hardCopyDestroyMethod: isHardCopyStored
        ? values.hardCopyDestroyMethod || ""
        : "",

      electronicDestroyMethod: isElectronicStored
        ? values.electronicDestroyMethod || ""
        : "",

      hardCopyDestroyCycle: isHardCopyStored
        ? values.hardCopyDestroyCycle || ""
        : "",

      electronicDestroyCycle: isElectronicStored
        ? values.electronicDestroyCycle || ""
        : "",
      destructionPeriodHardMonths: isHardCopyStored
        ? values.hardCopyDestroyCycle || ""
        : "",

      destructionPeriodElecMonths: isElectronicStored
        ? values.electronicDestroyCycle || ""
        : "",
    };
  };

  const handleFinish = async (values: any) => {
    const d = initialValues;

    const missingFields: string[] = [];

    if (!d.documentName && !d.DocumentName)
      missingFields.push("ชื่อเอกสาร/ข้อมูล (Step 1)");

    if (!d.classificationLevel && !d.classification && !d.ClassificationLevel)
      missingFields.push("การจัดชั้นของเอกสาร (Step 1)");

    if (!d.classificationReason && !d.reason && !d.ClassificationReason)
      missingFields.push("เหตุผลในการกำหนดชั้นความลับ (Step 1)");

    if (!d.dataRole && !d.selectedRole && !d.DataRole)
      missingFields.push("บทบาทและความรับผิดชอบ (Step 1)");

    if (!d.acquisitionMethod && !d.methodObtained && !d.AcquisitionMethod)
      missingFields.push("ได้ข้อมูลมาโดยวิธีใด (Step 2)");

    if (!isHardCopyStored && !isElectronicStored)
      missingFields.push("รูปแบบการจัดเก็บ: ต้องเลือกอย่างน้อย 1 อย่าง (Step 2)");

    if (isHardCopyStored) {
      if (
        !d.hardCopyLocation &&
        (!d.storageLocationHardCopy || d.storageLocationHardCopy === "-")
      )
        missingFields.push("สถานที่จัดเก็บ Hard copy (Step 2)");

      if (!d.hardCopyDuration && !d.retentionPeriodHardCopy)
        missingFields.push("ระยะเวลาจัดเก็บ Hard copy (Step 2)");
    }

    if (isElectronicStored) {
      if (
        !d.electronicLocation &&
        (!d.storageLocationElectronic || d.storageLocationElectronic === "-")
      )
        missingFields.push("สถานที่จัดเก็บ Electronic (Step 2)");

      if (!d.electronicDuration && !d.retentionPeriodElectronic)
        missingFields.push("ระยะเวลาจัดเก็บ Electronic (Step 2)");
    }

    if (missingFields.length > 0) {
      Modal.warning({
        title: "ข้อมูลในหน้าก่อนหน้าไม่ครบถ้วน",

        content: (
          <div>
            <p style={{ marginBottom: "12px" }}>
              กรุณากดย้อนกลับไปกรอกข้อมูลให้ครบถ้วนก่อนบันทึกข้อมูล
            </p>
          </div>
        ),

        okText: "รับทราบ",
      });

      return;
    }

    const cleanedValues = getCleanedValues(values);

    setPendingValues(cleanedValues);

    setIsConfirmVisible(true);
  };

  const handleConfirmSave = async () => {
    setIsConfirmVisible(false);

    if (onSubmit && pendingValues) {
      await onSubmit(pendingValues);

      setShowSuccess(true);
    }
  };

  const handleCancelSave = () => {
    setIsConfirmVisible(false);

    setPendingValues(null);
  };

  const handleDraftClick = async () => {
    const currentValues = form.getFieldsValue();

    const cleanedValues = getCleanedValues(currentValues);

    if (onSaveDraft) {
      await onSaveDraft(cleanedValues);
    }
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
      <SuccessModal visible={showSuccess} />

      <ConfirmSaveModal
        open={isConfirmVisible}
        onConfirm={handleConfirmSave}
        onCancel={handleCancelSave}
        loading={loading}
      />

      <div
        style={{
          maxWidth: "1100px",
          margin: "0 auto",
          backgroundColor: "#ffffff",
          borderRadius: "12px",
          boxShadow: "0 4px 20px rgba(0, 0, 0, 0.04)",
          padding: "40px",
        }}
      >
        <Form
          form={form}
          layout="vertical"
          onFinish={handleFinish}
          requiredMark={false}
        >
          <h2
            style={{
              margin: "0 0 32px 0",
              fontSize: "20px",
              color: "#111",
              fontWeight: 600,
            }}
          >
            การทำลายข้อมูล
          </h2>

          <div
            style={{
              border: "1px solid #e8e8e8",
              borderRadius: "8px",
              padding: "24px",
              backgroundColor: "#fff",
              display: "flex",
              flexDirection: "column",
              gap: "24px",
            }}
          >
            <div
              style={{
                border: "1px solid #eee",
                padding: "20px",
                borderRadius: "8px",
                backgroundColor: "#fff",
              }}
            >
              <p
                style={{
                  margin: "0 0 16px 0",
                  fontWeight: "bold",
                  fontSize: "15px",
                  color: "#444",
                }}
              >
                วิธีการทำลายข้อมูล
              </p>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item
                    name="hardCopyDestroyMethod"
                    label={
                      <span
                        style={{
                          display: "block",
                          lineHeight: "1.2",
                          minHeight: "36px",
                          color: isHardCopyStored ? "#444" : "#aaa",
                        }}
                      >
                        Hard copy{" "}
                        {isHardCopyStored && (
                          <span style={{ color: "red" }}>*</span>
                        )}
                        <span
                          style={{
                            display: "block",
                            fontSize: "11px",
                            color: isHardCopyStored ? "#bfbfbf" : "#bbb",
                            fontWeight: "normal",
                            marginTop: "2px",
                          }}
                        >
                          (ทำลายอย่างไร)
                        </span>
                      </span>
                    }
                    rules={[
                      {
                        required: isHardCopyStored,
                        message: "กรุณาระบุวิธีทำลายเอกสาร",
                      },
                    ]}
                  >
                    <Input
                      placeholder={
                        isHardCopyStored ? "กรุณาระบุ" : "ไม่ได้ระบุการจัดเก็บในรูปแบบนี้"
                      }
                      disabled={!isHardCopyStored}
                      style={{ height: 42, borderRadius: 6 }}
                    />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item
                    name="electronicDestroyMethod"
                    label={
                      <span
                        style={{
                          display: "block",
                          lineHeight: "1.2",
                          minHeight: "36px",
                          color: isElectronicStored ? "#444" : "#aaa",
                        }}
                      >
                        Electronic{" "}
                        {isElectronicStored && (
                          <span style={{ color: "red" }}>*</span>
                        )}
                        <span
                          style={{
                            display: "block",
                            fontSize: "11px",
                            color: isElectronicStored ? "#bfbfbf" : "#bbb",
                            fontWeight: "normal",
                            marginTop: "2px",
                          }}
                        >
                          (ทำลายอย่างไร)
                        </span>
                      </span>
                    }
                    rules={[
                      {
                        required: isElectronicStored,
                        message: "กรุณาระบุวิธีทำลายข้อมูล",
                      },
                    ]}
                  >
                    <Input
                      placeholder={
                        isElectronicStored
                          ? "กรุณาระบุ"
                          : "ไม่ได้ระบุการจัดเก็บในรูปแบบนี้"
                      }
                      disabled={!isElectronicStored}
                      style={{ height: 42, borderRadius: 6 }}
                    />
                  </Form.Item>
                </Col>
              </Row>
            </div>

            <div
              style={{
                border: "1px solid #eee",
                padding: "20px",
                borderRadius: "8px",
                backgroundColor: "#fff",
              }}
            >
              <p
                style={{
                  margin: "0 0 16px 0",
                  fontWeight: "bold",
                  fontSize: "15px",
                  color: "#444",
                }}
              >
                รอบการทำลายข้อมูล
              </p>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item
                    name="hardCopyDestroyCycle"
                    label={
                      <span
                        style={{
                          display: "block",
                          lineHeight: "1.2",
                          minHeight: "36px",
                          color: isHardCopyStored ? "#444" : "#aaa",
                        }}
                      >
                        Hard copy{" "}
                        {isHardCopyStored && (
                          <span style={{ color: "red" }}>*</span>
                        )}
                        <span
                          style={{
                            display: "block",
                            fontSize: "11px",
                            color: isHardCopyStored ? "#bfbfbf" : "#bbb",
                            fontWeight: "normal",
                            marginTop: "2px",
                          }}
                        >
                          (ระบุเป็นจำนวนเดือน)
                        </span>
                      </span>
                    }
                    rules={[
                      {
                        required: isHardCopyStored,
                        message: "กรุณาระบุรอบการทำลาย",
                      },
                    ]}
                  >
                    <Input
                      placeholder={
                        isHardCopyStored ? "กรุณาระบุ" : "ไม่ได้ระบุการจัดเก็บในรูปแบบนี้"
                      }
                      disabled={!isHardCopyStored}
                      style={{ height: 42, borderRadius: 6 }}
                    />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item
                    name="electronicDestroyCycle"
                    label={
                      <span
                        style={{
                          display: "block",
                          lineHeight: "1.2",
                          minHeight: "36px",
                          color: isElectronicStored ? "#444" : "#aaa",
                        }}
                      >
                        Electronic{" "}
                        {isElectronicStored && (
                          <span style={{ color: "red" }}>*</span>
                        )}
                        <span
                          style={{
                            display: "block",
                            fontSize: "11px",
                            color: isElectronicStored ? "#bfbfbf" : "#bbb",
                            fontWeight: "normal",
                            marginTop: "2px",
                          }}
                        >
                          (ระบุเป็นจำนวนเดือน)
                        </span>
                      </span>
                    }
                    rules={[
                      {
                        required: isElectronicStored,
                        message: "กรุณาระบุรอบการทำลาย",
                      },
                    ]}
                  >
                    <Input
                      placeholder={
                        isElectronicStored
                          ? "กรุณาระบุ"
                          : "ไม่ได้ระบุการจัดเก็บในรูปแบบนี้"
                      }
                      disabled={!isElectronicStored}
                      style={{ height: 42, borderRadius: 6 }}
                    />
                  </Form.Item>
                </Col>
              </Row>
            </div>
          </div>

          <div
            style={{
              display: "flex",
              justifyContent: "space-between",
              marginTop: "32px",
            }}
          >
            <Button
              type="default"
              onClick={onBack}
              disabled={loading}
              style={{
                padding: "0 24px",
                height: 46,
                borderRadius: "8px",
                fontWeight: 600,
              }}
            >
              &larr; ย้อนกลับ
            </Button>
            <div style={{ display: "flex", gap: "12px" }}>
              <Button
                type="default"
                onClick={handleDraftClick}
                loading={loading}
                style={{
                  padding: "0 24px",
                  height: 46,
                  borderRadius: "8px",
                  fontWeight: 600,
                }}
              >
                บันทึกเป็นแบบร่าง
              </Button>
              <Button
                type="primary"
                htmlType="submit"
                loading={loading}
                style={{
                  backgroundColor: "#003399",
                  padding: "0 24px",
                  height: 46,
                  borderRadius: "8px",
                  fontWeight: 600,
                }}
              >
                {loading ? "กำลังบันทึกข้อมูล..." : "บันทึกข้อมูล"}
              </Button>
            </div>
          </div>
        </Form>
      </div>
    </div>
  );
}
