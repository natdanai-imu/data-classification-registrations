"use client";
import {
  CheckCircleOutlined,
  CloseCircleOutlined,
  FileTextOutlined,
  LeftOutlined,
  PictureOutlined,
  UndoOutlined,
} from "@ant-design/icons";
import { Button, Col, Form, Image, Input, message, Row, Space, Spin } from "antd";
import dayjs from "dayjs";
import React, { useEffect, useState } from "react";

import ConfirmApprovePopup from '@/components/shared-components/confirmpopup/ConfirmApprovePopup';
import ConfirmRejectPopup from '@/components/shared-components/confirmpopup/ConfirmRejectPopup';
import ConfirmRollbackPopup from '@/components/shared-components/confirmpopup/ConfirmRollbackPopup';

interface ApprovalDestructionProps {
  recordData?: any;
  onBack: () => void;
  userRole?: string;
}

interface EvidenceData {
  src: string;
  fileName: string;
  fileSize: string;
}

export default function ApprovalDestruction({
  recordData,
  onBack,
  userRole,
}: ApprovalDestructionProps) {
  const [form] = Form.useForm();
  const [loading, setLoading] = useState<boolean>(false);
  const [evidenceFiles, setEvidenceFiles] = useState<EvidenceData[]>([]);
  const [imageLoading, setImageLoading] = useState<boolean>(false);
  const [currentStatus, setCurrentStatus] = useState<string>("");

  const [isApproveModalOpen, setIsApproveModalOpen] = useState(false);
  const [isRejectModalOpen, setIsRejectModalOpen] = useState(false);
  const [isRollbackModalOpen, setIsRollbackModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const disabledInputStyle = {
    height: 40,
    backgroundColor: "#f0f0f0",
    border: "none",
    color: "#555",
    borderRadius: "6px",
  };

  useEffect(() => {
    const fetchDestructionDetails = async () => {
      if (!recordData?.key) return;

      setLoading(true);
      try {
        const response = await fetch(
          `/api/Destruction/schedule/${recordData.key}`,
        );
        if (!response.ok) throw new Error("ไม่สามารถดึงข้อมูลรายละเอียดได้");

        const result = await response.json();
        const data = result.data?.data || {};

        form.setFieldsValue({
          lineManager: data.lineManager,
          department: data.department || recordData?.department || "-",
          sequenceCode: data.sequenceCode || `REG-${String(recordData?.key || "").padStart(4, "0")}`,
          docName: data.documentName || recordData?.docName || "-",
          docTypeElectronic: data.docTypeElectronic || "Electronic",
          destructionCycleElectronic: data.destructionCycleElectronic || "รอบการทำลาย (Electronic)",
          docTypeHardCopy: data.docTypeHardCopy || "Hard copy",
          destructionCycleHardCopy: data.destructionCycleHardCopy || "รอบการทำลาย (Hard copy)",
          actionStatus: data.isExecuted || data.actionStatus || "-",
          destructionDate: data.destructionDate ? dayjs(data.destructionDate).format("DD/MM/YYYY") : "-",
          itemCount: data.recordCount || "10",
          destroyMethod: data.destructionMethod || "ทำลายผ่านระบบ",
          operatorName: data.makerName || "-",
          inspectorName: data.checkerName || "-",
          headName: data.buHeadName || "-",
          remark: data.remark || "",
        });

        setCurrentStatus(
          (data.validateStatus || data.status || "").toString().trim(),
        );
      } catch (error) {
        console.error("Fetch Details Error:", error);
        message.error("เกิดข้อผิดพลาดในการดึงข้อมูลรายละเอียด");
      } finally {
        setLoading(false);
      }
    };
    const fetchEvidenceImage = async () => {
      if (!recordData?.key) return;

      setImageLoading(true);
      try {
        const response = await fetch(`/api/Evidence/list/${recordData.key}`);
        if (!response.ok) throw new Error("ไม่สามารถดึงไฟล์หลักฐานได้");

        const result = await response.json();

        if (
          result.success &&
          result.data &&
          Array.isArray(result.data.files) &&
          result.data.files.length > 0
        ) {
          const mappedFiles = result.data.files.map((file: any) => {
            const base64String = file.base64Content;
            const mimeType = file.mimeType || "image/jpeg";

            const imageSrc = base64String?.startsWith("data:")
              ? base64String
              : `data:${mimeType};base64,${base64String}`;

            const fileSizeInBytes = file.fileSize;
            const formattedSize = fileSizeInBytes
              ? fileSizeInBytes > 1024 * 1024
                ? `${(fileSizeInBytes / (1024 * 1024)).toFixed(2)} MB`
                : `${(fileSizeInBytes / 1024).toFixed(2)} KB`
              : "";

            return {
              src: imageSrc,
              fileName: file.fileName || "รูปภาพหลักฐาน",
              fileSize: formattedSize,
            };
          });

          setEvidenceFiles(mappedFiles);
        }
      } catch (error) {
        console.error("Fetch Evidence Image Error:", error);
      } finally {
        setImageLoading(false);
      }
    };
    fetchDestructionDetails();
    fetchEvidenceImage();
  }, [recordData, form]);

  const currentRole = String(userRole || "").trim().toLowerCase();
  const statusKey = currentStatus.trim().toLowerCase();

  const isChecker = currentRole === "checker";
  const isBuHead = currentRole === "buhead";
  const isAdmin = currentRole === "admin";

  const isDs01 = statusKey.startsWith("ds01");
  const isDs02 = statusKey.startsWith("ds02");
  const isDs03 = statusKey.startsWith("ds03");
  const isDs04 = statusKey.startsWith("ds04");

  let hideActionSection = false;
  if (isChecker) {
    hideActionSection = !isDs01;
  } else if (isBuHead) {
    hideActionSection = !isDs02;
  } else if (isAdmin) {
    hideActionSection = !(isDs01 || isDs02 || isDs03 || isDs04);
  } else {
    hideActionSection = true; 
  }

  const validateAndOpenModal = (actionType: "approve" | "reject" | "return") => {
    const remark = form.getFieldValue("approvalRemark");

    if ((actionType === "reject" || actionType === "return") && !remark?.trim()) {
      message.warning("กรุณาระบุข้อเสนอแนะก่อนทำการตีกลับหรือไม่อนุมัติ");
      return;
    }
    if (!recordData?.key) {
      message.error("ไม่พบรหัสเอกสารที่ต้องการดำเนินการ");
      return;
    }

    const allowedRoles = ["Checker", "BUHead", "Admin"];
    if (!allowedRoles.some((r) => r.toLowerCase() === currentRole)) {
      message.warning("คุณไม่มีสิทธิ์ดำเนินการ (Role ไม่ตรงกับขั้นตอน)");
      return;
    }

    const roleIsChecker = currentRole === "checker";
    const roleIsBuHead = currentRole === "buhead";
    if (roleIsChecker && !isDs01) {
      message.warning("Role Checker สามารถดำเนินการได้เฉพาะสถานะ DS01 เท่านั้น");
      return;
    }
    if (roleIsBuHead && !isDs02) {
      message.warning("Role BUHead สามารถดำเนินการได้เฉพาะสถานะ DS02 เท่านั้น");
      return;
    }
    if (!isDs01 && !isDs02) {
      message.warning(
        `ไม่สามารถดำเนินการได้ในสถานะปัจจุบัน (${currentStatus || "ไม่ระบุ"})`,
      );
      return;
    }

    if (actionType === "approve") setIsApproveModalOpen(true);
    if (actionType === "reject") setIsRejectModalOpen(true);
    if (actionType === "return") setIsRollbackModalOpen(true);
  };

  const executeAction = async (actionType: "approve" | "reject" | "return") => {
    try {
      setIsSubmitting(true);
      const remark = form.getFieldValue("approvalRemark");
      const stagePrefix = isDs02 ? "buhead" : "checker";

      const actionMap: Record<string, string> = {
        approve: "approve",
        reject: "reject",
        return: "return",
      };
      const actionPath = actionMap[actionType];

      const endpoint = `/api/Destruction/${stagePrefix}/${actionPath}/${recordData.key}`;

      const isBodyAction = actionType === "reject" || actionType === "return";
      const fetchOptions: RequestInit = isBodyAction
        ? {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
              remark: remark?.trim() || "",
              actionBy: userRole || "",
            }),
          }
        : { method: "POST" };

      const response = await fetch(endpoint, fetchOptions);

      if (!response.ok) {
        let errorMsg = "การดำเนินการไม่สำเร็จ";
        try {
          const errJson = await response.json();
          errorMsg = errJson?.message || errJson?.title || errorMsg;
        } catch (e) {
          void e;
        }
        throw new Error(errorMsg);
      }

      message.success(
        `ดำเนินการ ${actionType === "approve" ? "อนุมัติ" : actionType === "reject" ? "ไม่อนุมัติ" : "ตีกลับ"} สำเร็จ`,
      );
      
      setIsApproveModalOpen(false);
      setIsRejectModalOpen(false);
      setIsRollbackModalOpen(false);

      if (onBack) onBack();
    } catch (error) {
      const errMsg = error instanceof Error ? error.message : String(error);
      message.error(errMsg || "เกิดข้อผิดพลาดในการดำเนินการ");
    } finally {
      setIsSubmitting(false);
    }
  };

  const documentDetails = {
    documentName: form.getFieldValue("docName"),
    department: form.getFieldValue("department"),
    makerName: form.getFieldValue("operatorName"),
  };

  return (
    <Spin spinning={loading} description="กำลังโหลดข้อมูล...">
      <div
        style={{
          backgroundColor: "#f4f6f9",
          minHeight: "100vh",
          padding: "32px",
          fontFamily: "sans-serif",
        }}
      >
        <div style={{ maxWidth: "1100px", margin: "0 auto" }}>
          <div
            style={{
              display: "flex",
              alignItems: "center",
              marginBottom: "24px",
              position: "relative",
            }}
          >
            <Button
              type="text"
              icon={<LeftOutlined />}
              onClick={onBack}
              style={{ color: "#003399", fontWeight: 600, padding: 0 }}
            >
              ออกจากหน้านี้
            </Button>
            <h1
              style={{
                position: "absolute",
                left: "50%",
                transform: "translateX(-50%)",
                margin: 0,
                fontSize: "22px",
                fontWeight: "bold",
                color: "#333",
              }}
            >
              การทำลายข้อมูล
            </h1>
          </div>

          <Form form={form} layout="vertical">
            <div
              style={{
                backgroundColor: "#ffffff",
                borderRadius: "8px",
                border: "1px solid #e8e8e8",
                padding: "32px",
                marginBottom: "24px",
              }}
            >
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="lineManager" label="สายงาน">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="department" label="หน่วยงาน">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="sequenceCode" label="รหัสทะเบียนข้อมูล">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="docName" label="ชื่อเอกสารข้อมูล">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item
                    name="docTypeElectronic"
                    label="ประเภทเอกสารข้อมูล (Electronic)"
                  >
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item
                    name="destructionCycleElectronic"
                    label="รอบการทำลายข้อมูล (Electronic)"
                  >
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item
                    name="docTypeHardCopy"
                    label="ประเภทเอกสารข้อมูล (Hard copy)"
                  >
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item
                    name="destructionCycleHardCopy"
                    label="รอบการทำลายข้อมูล (Hard copy)"
                  >
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
            </div>

            <div
              style={{
                backgroundColor: "#ffffff",
                borderRadius: "8px",
                border: "1px solid #e8e8e8",
                padding: "32px",
                marginBottom: "24px",
              }}
            >
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="actionStatus" label="ดำเนินการ">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="destructionDate" label="วันที่ทำลาย">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="itemCount" label="จำนวนรายการข้อมูล">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="destroyMethod" label="ระบุวิธีทำลาย">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="operatorName" label="ชื่อผู้ดำเนินการ">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="inspectorName" label="ชื่อผู้ตรวจสอบ">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>
              <Row gutter={24}>
                <Col span={12}>
                  <Form.Item name="headName" label="ชื่อหัวหน้าหน่วยงาน">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item name="remark" label="หมายเหตุ">
                    <Input disabled style={disabledInputStyle} />
                  </Form.Item>
                </Col>
              </Row>

              <div style={{ marginTop: "16px", marginBottom: "24px" }}>
                <span
                  style={{
                    display: "block",
                    marginBottom: "8px",
                    fontSize: "14px",
                    color: "#333",
                  }}
                >
                  หลักฐานการทำลาย
                </span>
                <div
                  style={{
                    border: "1px solid #d9d9d9",
                    borderRadius: "8px",
                    padding: "40px",
                    display: "flex",
                    flexDirection: "column",
                    justifyContent: "center",
                    alignItems: "center",
                    backgroundColor: "#fafafa",
                    gap: "32px",
                    minHeight: "200px",
                  }}
                >
                  {imageLoading ? (
                    <div
                      style={{
                        display: "flex",
                        flexDirection: "column",
                        alignItems: "center",
                        gap: "12px",
                      }}
                    >
                      <Spin />
                      <span style={{ color: "#999", fontSize: "14px" }}>
                        กำลังโหลดรูปภาพ...
                      </span>
                    </div>
                  ) : evidenceFiles.length > 0 ? (
                    <Image.PreviewGroup>
                      {evidenceFiles.map((file, index) => (
                        <div
                          key={index}
                          style={{
                            display: "flex",
                            flexDirection: "column",
                            alignItems: "center",
                          }}
                        >
                          <Image
                            src={file.src}
                            alt={`หลักฐานการทำลาย ${index + 1}`}
                            style={{
                              maxHeight: "300px",
                              objectFit: "contain",
                              borderRadius: "8px",
                              boxShadow: "0 2px 8px rgba(0,0,0,0.1)",
                            }}
                          />
                          <div
                            style={{
                              marginTop: "12px",
                              display: "flex",
                              alignItems: "center",
                              gap: "8px",
                            }}
                          >
                            <PictureOutlined style={{ color: "#003399" }} />
                            <span style={{ fontSize: "14px", color: "#555" }}>
                              {file.fileName}{" "}
                              <span style={{ color: "#999", fontSize: "12px" }}>
                                ({file.fileSize})
                              </span>
                            </span>
                          </div>
                        </div>
                      ))}
                    </Image.PreviewGroup>
                  ) : (
                    <span style={{ color: "#999" }}>ไม่พบไฟล์หลักฐานภาพถ่าย</span>
                  )}
                </div>
              </div>

              {!hideActionSection && (
                <Form.Item
                  name="approvalRemark"
                  label="ข้อเสนอแนะ"
                  style={{ marginBottom: 0 }}
                >
                  <Input.TextArea
                    rows={4}
                    maxLength={2000}
                    showCount
                    placeholder="กรุณาระบุ"
                    style={{ borderRadius: "6px" }}
                  />
                </Form.Item>
              )}
            </div>

            {!hideActionSection && (
              <div
                style={{
                  display: "flex",
                  justifyContent: "space-between",
                  alignItems: "center",
                  padding: "0 8px",
                }}
              >
                <span style={{ color: "#666", fontSize: "14px" }}>
                  ตรวจสอบข้อมูลครบถ้วนแล้วดำเนินการ
                </span>
                <Space size="middle">
                  <Button
                    icon={<UndoOutlined />}
                    onClick={() => validateAndOpenModal("return")}
                    style={{
                      color: "#722ED1",
                      borderColor: "#722ED1",
                      backgroundColor: "#F9F0FF",
                      height: 42,
                      borderRadius: 6,
                      fontWeight: 500,
                    }}
                  >
                    ตีกลับ
                  </Button>
                  <Button
                    icon={<CloseCircleOutlined />}
                    onClick={() => validateAndOpenModal("reject")}
                    style={{
                      backgroundColor: "#E02424",
                      color: "#fff",
                      height: 42,
                      borderRadius: 6,
                      fontWeight: 500,
                    }}
                  >
                    ไม่อนุมัติ
                  </Button>
                  <Button
                    type="primary"
                    icon={<CheckCircleOutlined />}
                    onClick={() => validateAndOpenModal("approve")}
                    style={{
                      backgroundColor: "#0E9F6E",
                      color: "#fff",
                      border: "none",
                      height: 42,
                      borderRadius: 6,
                      fontWeight: 500,
                    }}
                  >
                    อนุมัติข้อมูล
                  </Button>
                </Space>
              </div>
            )}
          </Form>
        </div>
      </div>

      {/* Render Popups ด้านล่างสุด */}
      <ConfirmApprovePopup
        open={isApproveModalOpen}
        onCancel={() => setIsApproveModalOpen(false)}
        onConfirm={() => executeAction("approve")}
        isLoading={isSubmitting}
        documentDetails={documentDetails}
      />

      <ConfirmRejectPopup
        open={isRejectModalOpen}
        onCancel={() => setIsRejectModalOpen(false)}
        onConfirm={() => executeAction("reject")}
        isLoading={isSubmitting}
        documentDetails={documentDetails}
      />

      <ConfirmRollbackPopup
        open={isRollbackModalOpen}
        onCancel={() => setIsRollbackModalOpen(false)}
        onConfirm={() => executeAction("return")}
        isLoading={isSubmitting}
        documentDetails={documentDetails}
      />

    </Spin>
  );
}