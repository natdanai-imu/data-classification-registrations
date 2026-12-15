"use client";

import { LeftOutlined } from "@ant-design/icons";
import {
  Button,
  Card,
  Checkbox,
  Col,
  Divider,
  Input,
  message,
  Row,
  Skeleton,
  Space,
  Typography,
} from "antd";
import dayjs from "dayjs";
import { useSearchParams } from "next/navigation";
import React, { useEffect, useState } from "react";
import {
  type ApprovalButtonConfig,
  getVisibleApprovalButtons,
  nextStatusMapping,
} from "@/components/shared-components/approvalConfig";
import StatusBadge from "@/components/shared-components/StatusBadge";
import { usePermission } from "@/config/PermissionContext";
import { MiddleApi } from "@/services/middle.service";

import ConfirmRejectPopup from '@/components/shared-components/confirmpopup/ConfirmRejectPopup';
import ConfirmApprovePopup from '@/components/shared-components/confirmpopup/ConfirmApprovePopup';
import ConfirmRollbackPopup from '@/components/shared-components/confirmpopup/ConfirmRollbackPopup';

interface ApprovalPageProps {
  onBack?: () => void;
}

export default function ApprovalPage({ onBack }: ApprovalPageProps) {
  const searchParams = useSearchParams();
  const dataId = searchParams.get("id");

  const { role, can } = usePermission();
  const currentRole = role || "";

  const [loading, setLoading] = useState<boolean>(false);
  const [data, setData] = useState<any | null>(null);
  const [comment, setComment] = useState("");
  const seqParam = searchParams.get("seq");

  const [isRejectModalOpen, setIsRejectModalOpen] = useState(false);
  const [isApproveModalOpen, setIsApproveModalOpen] = useState(false);
  const [isRollbackModalOpen, setIsRollbackModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    const fetchDetail = async () => {
      if (!dataId) {
        console.warn("ไม่พบ dataId จาก URL SearchParams");
        return;
      }
      setLoading(true);
      try {
        const res = await MiddleApi(`/api/Registration/${dataId}`, {
          method: "GET",
        });
        if (res) {
          const actualData = res?.data?.data || res?.data || res?.result || res;
          setData(actualData);
        }
      } catch (error) {
        console.error("Fetch Detail Error:", error);
        message.error("ไม่สามารถโหลดข้อมูลมาตรวจสอบได้");
      } finally {
        setLoading(false);
      }
    };
    fetchDetail();
  }, [dataId]);

  const currentStatusKey = (data?.validateStatus || "").toLowerCase();
  const authorizedApprovalButtons = data
    ? getVisibleApprovalButtons(currentStatusKey, {
        role: currentRole,
        can,
      })
    : [];

  const isActionVisible = authorizedApprovalButtons.length > 0;

  const processAction = async (actionKey: string, nextStatus: string, currentStatus: string) => {
    try {
      setLoading(true);
      const storedUser = JSON.parse(localStorage.getItem("auth2_user") || "{}");
      const actorName = storedUser?.name || storedUser?.username || "ไม่ระบุชื่อ";

      const updatePayload = {
        ...data,
        validateStatus: nextStatus,
        approverName: actorName,
      };

      const endpointMap: Record<string, Record<string, string>> = {
        ck01: {
          approve: `/api/Registration/checker-approve/${dataId}`,
          reject: `/api/Registration/checker-reject/${dataId}`,
          rollback: `/api/Registration/checker-return/${dataId}`,
        },
        bu01: {
          approve: `/api/Registration/buhead-approve/${dataId}`,
          reject: `/api/Registration/buhead-reject/${dataId}`,
          rollback: `/api/Registration/buhead-return/${dataId}`,
        },
      };

      const endpoint = endpointMap[currentStatus]?.[actionKey];
      if (!endpoint) {
        message.warning("ไม่พบ endpoint สำหรับสถานะและการกระทำนี้");
        return false;
      }

      const urlWithActor =
        actionKey === "approve"
          ? `${endpoint}?approverName=${encodeURIComponent(actorName)}`
          : endpoint;

      let requestBody: any;
      const requestHeaders: Record<string, string> = {};

      if (actionKey === "reject" || actionKey === "rollback") {
        requestBody = JSON.stringify({
          remark: comment.trim(),
          actionBy: actorName,
        });
        requestHeaders["Content-Type"] = "application/json";
      } else {
        requestBody = JSON.stringify(updatePayload);
        requestHeaders["Content-Type"] = "application/json";
      }

      const res = await MiddleApi(urlWithActor, {
        method: "POST",
        headers: requestHeaders,
        body: requestBody,
      });

      if (!res || res?.status === 400 || res?.status === 500 || res?.status === "fail") {
        message.error(res?.message || res?.title || "ดำเนินการไม่สำเร็จ กรุณาลองใหม่อีกครั้ง");
        return false;
      }

      setData((prev: any) => (prev ? { ...prev, validateStatus: nextStatus } : prev));

      if (actionKey === "rollback") message.success("ดำเนินการตีกลับข้อมูลเรียบร้อย");
      if (actionKey === "reject") message.error("ปฏิเสธการอนุมัติเรียบร้อย");
      if (actionKey === "approve") message.success("อนุมัติข้อมูลเสร็จสิ้น");

      setTimeout(() => {
        onBack ? onBack() : window.history.back();
      }, 1500);

      return true;
    } catch (error) {
      console.error("เกิดข้อผิดพลาดในการอัปเดตสถานะ:", error);
      message.error("ไม่สามารถอัปเดตสถานะข้อมูลได้ กรุณาลองใหม่อีกครั้ง");
      return false;
    } finally {
      setLoading(false);
    }
  };

  const handleApprovalClick = async (actionKey: string) => {
    const currentStatus = (data?.validateStatus || "").toLowerCase();
    const nextStatus = nextStatusMapping[currentStatus]?.[actionKey];

    if (!nextStatus) {
      message.warning("ไม่พบการตั้งค่าเปลี่ยนสถานะสำหรับขั้นตอนนี้");
      return;
    }

    const roleForStatus: Record<string, string[]> = {
      ck01: ["Checker", "Admin"],
      bu01: ["BUHead", "Admin"],
    };
    const allowedRoles = roleForStatus[currentStatus];
    if (
      !allowedRoles ||
      !allowedRoles.some(
        (roleName) => roleName.toLowerCase() === String(currentRole).toLowerCase(),
      )
    ) {
      message.warning("คุณไม่มีสิทธิ์ดำเนินการสำหรับสถานะนี้ (Role ไม่ตรงกับขั้นตอน)");
      return;
    }

    if (actionKey === "reject" || actionKey === "rollback") {
      if (!comment.trim()) {
        message.warning(
          actionKey === "reject"
            ? "กรุณาระบุเหตุผลในการไม่อนุมัติ"
            : "กรุณาระบุเหตุผลในการตีกลับ",
        );
        return;
      }
    }

    if (actionKey === "reject") setIsRejectModalOpen(true);
    if (actionKey === "approve") setIsApproveModalOpen(true);
    if (actionKey === "rollback") setIsRollbackModalOpen(true);
  };

  const handleConfirmReject = async () => {
    setIsSubmitting(true);
    const currentStatus = (data?.validateStatus || "").toLowerCase();
    const nextStatus = nextStatusMapping[currentStatus]?.["reject"];
    const success = await processAction("reject", nextStatus, currentStatus);
    setIsSubmitting(false);
    if (success) setIsRejectModalOpen(false);
  };

  const handleConfirmApprove = async () => {
    setIsSubmitting(true);
    const currentStatus = (data?.validateStatus || "").toLowerCase();
    const nextStatus = nextStatusMapping[currentStatus]?.["approve"];
    const success = await processAction("approve", nextStatus, currentStatus);
    setIsSubmitting(false);
    if (success) setIsApproveModalOpen(false);
  };

  const handleConfirmRollback = async () => {
    setIsSubmitting(true);
    const currentStatus = (data?.validateStatus || "").toLowerCase();
    const nextStatus = nextStatusMapping[currentStatus]?.["rollback"];
    const success = await processAction("rollback", nextStatus, currentStatus);
    setIsSubmitting(false);
    if (success) setIsRollbackModalOpen(false);
  };

  const sectionTitleStyle = {
    fontWeight: 700,
    fontSize: "16px",
    color: "#333",
    marginBottom: "16px",
  };
  const boxContainerStyle = {
    background: "#fff",
    padding: "24px",
    borderRadius: "8px",
    boxShadow: "0 2px 8px rgba(0,0,0,0.02)",
    border: "1px solid #F0F0F0",
    marginBottom: "24px",
  };
  const subBoxStyle = {
    border: "1px solid #ccc",
    borderRadius: "8px",
    padding: "20px",
    marginBottom: "20px",
    backgroundColor: "#fafafa",
  };
  const blueBoxStyle = {
    border: "1px solid #1A56DB",
    borderRadius: "8px",
    padding: "24px",
    marginBottom: "20px",
    backgroundColor: "#fafafa",
  };
  const innerGreyBoxStyle = {
    border: "1px solid #E5E7EB",
    borderRadius: "8px",
    padding: "20px",
    marginBottom: "20px",
    backgroundColor: "#fafafa",
  };
  const disabledInputStyle = {
    backgroundColor: "#f5f5f5",
    color: "#555",
    cursor: "not-allowed",
  };

  const renderValue = (val: any) => {
    if (val === null || val === undefined || val === "" || val === "null")
      return "-";
    if (Array.isArray(val)) return val.length > 0 ? val.join(", ") : "-";
    return String(val);
  };

  return (
    <div
      style={{
        backgroundColor: "#f4f6f9",
        minHeight: "100vh",
        padding: "40px 20px",
        fontFamily: "sans-serif",
      }}
    >
      <div
        style={{
          maxWidth: "1400px",
          margin: "0 auto",
          padding: "0 40px",
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          marginBottom: "30px",
          position: "relative",
        }}
      >
        <Button
          type="text"
          icon={<LeftOutlined />}
          onClick={() => (onBack ? onBack() : window.history.back())}
          style={{ color: "#003399", fontWeight: 600, fontSize: "16px" }}
        >
          ออกจากหน้านี้
        </Button>
        <h2
          style={{
            margin: 0,
            fontSize: "24px",
            color: "#333",
            position: "absolute",
            left: "50%",
            transform: "translateX(-50%)",
            fontWeight: 500,
          }}
        >
          รายละเอียดข้อมูล
        </h2>

        <StatusBadge statusKey={data?.validateStatus} />
      </div>

      <div
        style={{
          maxWidth: "1000px",
          margin: "0 auto",
          background: "#ffffff",
          borderRadius: "12px",
          padding: "40px 32px",
          boxShadow: "0 4px 20px rgba(0,0,0,0.05)",
        }}
      >
        {loading ? (
          <Skeleton active paragraph={{ rows: 15 }} />
        ) : (
          <>
            {/* กล่องข้อมูล */}
            <div style={boxContainerStyle}>
              <div style={sectionTitleStyle}>ข้อมูล</div>
              <Space
                orientation="vertical"
                size="large"
                style={{ width: "100%" }}
              >
                <Row gutter={24}>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>เจ้าของเอกสาร</div>
                    <Input
                      value={renderValue(data?.makerName)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>หน่วยงาน</div>
                    <Input
                      value={renderValue(data?.department || data?.departMent || data?.sourceFrom || data?.associatedOwnerDept)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>
                <Row gutter={24}>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>รหัส ROPA</div>
                    <Input
                      value={renderValue(data?.ropaId || data?.ropaID)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>รหัสทะเบียนข้อมูล</div>
                    <Input
                      value={renderValue(data?.makerCode)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>

                <div>
                  <div style={{ marginBottom: "8px" }}>ชื่อเอกสาร/ข้อมูล</div>
                  <Input.TextArea
                    rows={2}
                    value={renderValue(data?.documentName)}
                    disabled
                    style={{ ...disabledInputStyle, borderRadius: "8px" }}
                  />
                </div>
                <Row gutter={24}>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>ประเภทเอกสาร/ข้อมูล</div>
                    <Input
                      value={renderValue(data?.documentType)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      มีการทำสำเนาข้อมูลหรือไม่
                    </div>
                    <Input
                      value={renderValue(data?.hasCopies)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>
                <Row gutter={24}>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      การจัดชั้นของเอกสาร/ข้อมูล <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={renderValue(data?.classificationLevel)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      เหตุผลในการกำหนดชั้นความลับ <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={renderValue(data?.classificationReason)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>
                <Row gutter={24}>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      รายละเอียดของเอกสาร/ข้อมูล
                    </div>
                    <Input
                      value={renderValue(data?.dataDescription)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      วัตถุประสงค์ (ความจำเป็นในการจัดทำ/ใช้ข้อมูล)
                    </div>
                    <Input
                      value={renderValue(data?.purpose || data?.purPose)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>
                <Row gutter={24}>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      บทบาทและความรับผิดชอบ <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={renderValue(data?.dataRole)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                  <Col span={12}>
                    <div style={{ marginBottom: "8px" }}>
                      กรณีเป็น Data User โปรดระบุชื่อ Data Owner
                    </div>
                    <Input
                      value={renderValue(data?.associatedOwnerDept)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>
                <Row gutter={24}>
                  <Col span={24}>
                    <div style={{ marginBottom: "8px" }}>หมายเหตุจากเอกสาร</div>
                    <Input.TextArea
                      rows={2}
                      value={renderValue(data?.remark || data?.reMark)}
                      disabled
                      style={{ ...disabledInputStyle, borderRadius: "8px" }}
                    />
                  </Col>
                </Row>
              </Space>
            </div>

            {/* หมวดการจัดทำข้อมูล */}
            <div style={boxContainerStyle}>
              <div style={sectionTitleStyle}>การจัดทำข้อมูล</div>
              <Space
                orientation="vertical"
                size="large"
                style={{ width: "100%" }}
              >
                <div>
                  <div style={{ marginBottom: "8px" }}>
                    ได้ข้อมูลมาโดยวิธีใด
                  </div>
                  <Input.TextArea
                    rows={3}
                    value={renderValue(data?.acquisitionMethod)}
                    disabled
                    showCount
                    maxLength={2000}
                    style={{ ...disabledInputStyle, borderRadius: "8px" }}
                  />
                </div>
                <div>
                  <div style={{ marginBottom: "12px", color: "#555" }}>
                    กรณีเป็นผู้รับข้อมูล โปรดระบุว่าได้รับข้อมูลมาจากไหน
                  </div>
                  <Row gutter={16}>
                    <Col xs={24} sm={12}>
                      <div
                        style={{
                          border: "1px solid #d9d9d9",
                          padding: "10px 16px",
                          borderRadius: "6px",
                          backgroundColor: "#f5f5f5",
                          marginBottom: "8px",
                        }}
                      >
                        <Checkbox
                          checked={
                            !!(data?.sourceFrom && data?.sourceFrom !== "-")
                          }
                          disabled
                        >
                          แผนก
                        </Checkbox>
                      </div>
                      <Input
                        value={renderValue(data?.sourceFrom)}
                        disabled
                        style={{
                          ...disabledInputStyle,
                          height: 42,
                          borderRadius: "6px",
                        }}
                      />
                    </Col>
                    <Col xs={24} sm={12}>
                      <div
                        style={{
                          border: "1px solid #d9d9d9",
                          padding: "10px 16px",
                          borderRadius: "6px",
                          backgroundColor: "#f5f5f5",
                          marginBottom: "8px",
                        }}
                      >
                        <Checkbox
                          checked={
                            !!(
                              data?.storageSystemsCmdb &&
                              data?.storageSystemsCmdb.length > 0 &&
                              data?.storageSystemsCmdb !== "-"
                            )
                          }
                          disabled
                        >
                          ระบบ
                        </Checkbox>
                      </div>
                      <Input
                        value={renderValue(data?.storageSystemsCmdb)}
                        disabled
                        suffix={
                          <div
                            style={{
                              width: 0,
                              height: 0,
                              borderLeft: "4px solid transparent",
                              borderRight: "4px solid transparent",
                              borderTop: "5px solid #888",
                              marginTop: "2px",
                            }}
                          />
                        }
                        style={{
                          ...disabledInputStyle,
                          height: 42,
                          borderRadius: "6px",
                        }}
                      />
                    </Col>
                  </Row>
                </div>
              </Space>
            </div>

            {/* หมวดการจัดเก็บข้อมูล */}
            <div style={boxContainerStyle}>
              <div style={sectionTitleStyle}>การจัดเก็บข้อมูล</div>
              <div
                style={{ fontWeight: 500, marginBottom: "20px", color: "#444" }}
              >
                วิธีการจัดเก็บต้นฉบับและสำเนา
              </div>

              {/* Hard Copy Box */}
              <div style={blueBoxStyle}>
                <Checkbox
                  checked={
                    !!(
                      data?.storageLocationHardCopy &&
                      data?.storageLocationHardCopy !== "-"
                    )
                  }
                  disabled
                  style={{ fontWeight: 600, marginBottom: "16px" }}
                >
                  Hard copy
                </Checkbox>
                <Row gutter={24}>
                  <Col span={12}>
                    <div
                      style={{
                        marginBottom: "6px",
                        fontSize: "13px",
                        color: "#555",
                      }}
                    >
                      สถานที่จัดเก็บ <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={renderValue(data?.storageLocationHardCopy)}
                      disabled
                      style={disabledInputStyle}
                    />
                  </Col>
                  <Col span={12}>
                    <div
                      style={{
                        marginBottom: "6px",
                        fontSize: "13px",
                        color: "#555",
                      }}
                    >
                      กรณีทำสำเนา ระบุรายละเอียดในการจัดเก็บ
                    </div>
                    <Input value="-" disabled style={disabledInputStyle} />
                  </Col>
                </Row>
              </div>

              {/* Electronic Box */}
              <div style={blueBoxStyle}>
                <Checkbox
                  checked={
                    !!(
                      data?.storageLocationElectronic &&
                      data?.storageLocationElectronic !== "-"
                    )
                  }
                  disabled
                  style={{ fontWeight: 600, marginBottom: "16px" }}
                >
                  Electronic
                </Checkbox>
                <Row gutter={24} style={{ marginBottom: "16px" }}>
                  <Col span={12}>
                    <div
                      style={{
                        marginBottom: "6px",
                        fontSize: "13px",
                        color: "#555",
                      }}
                    >
                      สถานที่จัดเก็บ <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={renderValue(data?.storageLocationElectronic)}
                      disabled
                      style={disabledInputStyle}
                    />
                  </Col>
                  <Col span={12}>
                    <div
                      style={{
                        marginBottom: "6px",
                        fontSize: "13px",
                        color: "#555",
                      }}
                    >
                      กรณีทำสำเนา ระบุรายละเอียดในการจัดเก็บ
                    </div>
                    <Input value="-" disabled style={disabledInputStyle} />
                  </Col>
                </Row>
                <div>
                  <div
                    style={{
                      marginBottom: "6px",
                      fontSize: "13px",
                      color: "#555",
                    }}
                  >
                    ที่เก็บไว้ใน ระบบต่างๆ/Database (Multi - select จาก CMDB)
                  </div>
                  <Input
                    value={renderValue(data?.storageSystemsCmdb)}
                    disabled
                    style={disabledInputStyle}
                  />
                </div>
              </div>

              <div
                style={{
                  fontWeight: 600,
                  margin: "24px 0 16px 0",
                  color: "#333",
                }}
              >
                ระยะเวลาในการจัดเก็บ
              </div>
              <Row gutter={24}>
                <Col span={8}>
                  <div
                    style={{
                      border: "1px solid #eee",
                      padding: "16px",
                      borderRadius: "8px",
                      backgroundColor: "#fafafa",
                    }}
                  >
                    <div style={{ fontWeight: 600, marginBottom: "12px" }}>
                      Hard copy
                    </div>
                    <div
                      style={{
                        fontSize: "12px",
                        color: "#666",
                        marginBottom: "6px",
                      }}
                    >
                      ระยะเวลาในการเก็บเท่าไร <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={
                        data?.retentionPeriodHardCopy
                          ? `${data.retentionPeriodHardCopy} เดือน`
                          : "-"
                      }
                      disabled
                      style={disabledInputStyle}
                    />
                  </div>
                </Col>
                <Col span={8}>
                  <div
                    style={{
                      border: "1px solid #eee",
                      padding: "16px",
                      borderRadius: "8px",
                      backgroundColor: "#fafafa",
                    }}
                  >
                    <div style={{ fontWeight: 600, marginBottom: "12px" }}>
                      Electronic
                    </div>
                    <div
                      style={{
                        fontSize: "12px",
                        color: "#666",
                        marginBottom: "6px",
                      }}
                    >
                      ระยะเวลาในการเก็บเท่าไร <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input
                      value={
                        data?.retentionPeriodElectronic
                          ? `${data.retentionPeriodElectronic} เดือน`
                          : "-"
                      }
                      disabled
                      style={disabledInputStyle}
                    />
                  </div>
                </Col>
                <Col span={8}>
                  <div
                    style={{
                      border: "1px solid #eee",
                      padding: "16px",
                      borderRadius: "8px",
                      backgroundColor: "#fafafa",
                    }}
                  >
                    <div style={{ fontWeight: 600, marginBottom: "12px" }}>
                      System
                    </div>
                    <div
                      style={{
                        fontSize: "12px",
                        color: "#666",
                        marginBottom: "6px",
                      }}
                    >
                      ระยะเวลาในการเก็บเท่าไร <span style={{ color: "red" }}>*</span>
                    </div>
                    <Input value="-" disabled style={disabledInputStyle} />
                  </div>
                </Col>
              </Row>
            </div>

            <div style={boxContainerStyle}>
              <div style={sectionTitleStyle}>การใช้งานข้อมูล</div>
              <div style={{ fontWeight: 600, marginBottom: "16px" }}>
                มาตรการการเข้าถึงข้อมูล
              </div>
              <Row gutter={24} style={{ marginBottom: "20px" }}>
                <Col span={12}>
                  <div style={subBoxStyle}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#555",
                      }}
                    >
                      Hard copy
                    </div>
                    <div style={{ marginBottom: "12px" }}>
                      <div
                        style={{
                          fontSize: "12px",
                          color: "#666",
                          marginBottom: "4px",
                        }}
                      >
                        ใครสามารถเข้าถึงข้อมูลนี้ได้{" "}
                        <span style={{ color: "red" }}>*</span>
                      </div>
                      <Input
                        value={renderValue(data?.accessMeasureHardCopy)}
                        disabled
                        style={disabledInputStyle}
                      />
                    </div>
                  </div>
                </Col>
                <Col span={12}>
                  <div style={subBoxStyle}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#555",
                      }}
                    >
                      Electronic
                    </div>
                    <div style={{ marginBottom: "12px" }}>
                      <div
                        style={{
                          fontSize: "12px",
                          color: "#666",
                          marginBottom: "4px",
                        }}
                      >
                        ใครสามารถเข้าถึงข้อมูลนี้ได้{" "}
                        <span style={{ color: "red" }}>*</span>
                      </div>
                      <Input
                        value={renderValue(data?.accessMeasureElectronic)}
                        disabled
                        style={disabledInputStyle}
                      />
                    </div>
                  </div>
                </Col>
              </Row>
              <div style={{ fontWeight: 600, marginBottom: "16px" }}>
                การส่งต่อข้อมูลภายในองค์กร
              </div>
              <Row gutter={24}>
                <Col span={12}>
                  <div style={subBoxStyle}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#555",
                      }}
                    >
                      Hard copy
                    </div>
                    <Input
                      value={renderValue(data?.internalForwardHardCopy)}
                      disabled
                      style={disabledInputStyle}
                    />
                  </div>
                </Col>
                <Col span={12}>
                  <div style={subBoxStyle}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#555",
                      }}
                    >
                      Electronic
                    </div>
                    <Input
                      value={renderValue(data?.internalForwardElectronic)}
                      disabled
                      style={disabledInputStyle}
                    />
                  </div>
                </Col>
              </Row>
            </div>

            <div style={boxContainerStyle}>
              <div style={sectionTitleStyle}>
                การเปิดเผยข้อมูลให้หน่วยงาน/บุคคลภายนอก
              </div>
              <div style={{ fontWeight: 500, marginBottom: "12px" }}>
                มีการเปิดเผยข้อมูลสู่ภายนอกองค์กรหรือไม่
              </div>
              <Row gutter={24} style={{ marginBottom: "20px" }}>
                <Col span={12}>
                  <div
                    style={{
                      fontSize: "12px",
                      color: "#666",
                      marginBottom: "4px",
                    }}
                  >
                    Hard copy
                  </div>
                  <Input
                    value={renderValue(data?.isDisclosedExternallyHardCopy)}
                    disabled
                    style={disabledInputStyle}
                  />
                </Col>
                <Col span={12}>
                  <div
                    style={{
                      fontSize: "12px",
                      color: "#666",
                      marginBottom: "4px",
                    }}
                  >
                    Electronic
                  </div>
                  <Input
                    value={renderValue(data?.isDisclosedExternallyElectronic)}
                    disabled
                    style={disabledInputStyle}
                  />
                </Col>
              </Row>
              <div
                style={{ fontWeight: 600, marginBottom: "12px", color: "#444" }}
              >
                หน่วยงานภายนอก/บุคคลภายนอกที่เปิดเผย
              </div>
              <Row gutter={16} style={{ marginBottom: "16px" }}>
                <Col span={12}>
                  <div
                    style={{
                      fontSize: "12px",
                      color: "#666",
                      marginBottom: "4px",
                    }}
                  >
                    ชื่อหน่วยงานภายนอกหรือชื่อบุคคลภายนอก{" "}
                    <span style={{ color: "red" }}>*</span>
                  </div>
                  <Input
                    value={renderValue(data?.externalReceiverName)}
                    disabled
                    style={disabledInputStyle}
                  />
                </Col>
                <Col span={12}>
                  <div
                    style={{
                      fontSize: "12px",
                      color: "#666",
                      marginBottom: "4px",
                    }}
                  >
                    วัตถุประสงค์ในการเปิดเผย
                  </div>
                  <Input
                    value={renderValue(data?.disclosurePurpose)}
                    disabled
                    style={disabledInputStyle}
                  />
                </Col>
              </Row>
              <Row gutter={16}>
                <Col span={12}>
                  <div
                    style={{
                      fontSize: "12px",
                      color: "#666",
                      marginBottom: "4px",
                    }}
                  >
                    เปิดเผยโดยผ่านช่องทางใด <span style={{ color: "red" }}>*</span>
                  </div>
                  <Input
                    value={renderValue(data?.disclosureChannel)}
                    disabled
                    style={disabledInputStyle}
                  />
                </Col>
                <Col span={12}>
                  <div
                    style={{
                      fontSize: "12px",
                      color: "#666",
                      marginBottom: "4px",
                    }}
                  >
                    กรณีเปิดเผยผ่านช่องทาง Email โปรดระบุ Email ผู้ส่ง{" "}
                    <span style={{ color: "red" }}>*</span>
                  </div>
                  <Input
                    value={renderValue(data?.disclosureEmailSender)}
                    disabled
                    style={disabledInputStyle}
                  />
                </Col>
              </Row>
            </div>

            {/* หมวดการทำลายข้อมูล */}
            <div style={boxContainerStyle}>
              <div style={sectionTitleStyle}>การทำลายข้อมูล</div>
              <div
                style={{ fontWeight: 500, marginBottom: "12px", color: "#333" }}
              >
                วิธีการทำลายข้อมูล
              </div>
              <div style={innerGreyBoxStyle}>
                <Row gutter={24}>
                  <Col span={12}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#444",
                      }}
                    >
                      Hard copy
                    </div>
                    <Input
                      value={renderValue(data?.destructionMethodHardCopy)}
                      disabled
                      style={disabledInputStyle}
                    />
                  </Col>
                  <Col span={12}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#444",
                      }}
                    >
                      Electronic
                    </div>
                    <Input
                      value={renderValue(data?.destructionMethodElectronic)}
                      disabled
                      style={disabledInputStyle}
                    />
                  </Col>
                </Row>
              </div>
              <div
                style={{ fontWeight: 500, marginBottom: "12px", color: "#333" }}
              >
                รอบการทำลายข้อมูล
              </div>
              <div style={innerGreyBoxStyle}>
                <Row gutter={24}>
                  <Col span={12}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#444",
                      }}
                    >
                      Hard copy
                    </div>
                    <Input
                      value={
                        data?.destructionPeriodHardMonths
                          ? `${data.destructionPeriodHardMonths} เดือน`
                          : renderValue(data?.destructionCycleHardCopy)
                      }
                      disabled
                      style={disabledInputStyle}
                    />
                  </Col>
                  <Col span={12}>
                    <div
                      style={{
                        fontWeight: 600,
                        marginBottom: "12px",
                        color: "#444",
                      }}
                    >
                      Electronic
                    </div>
                    <Input
                      value={
                        data?.destructionPeriodElecMonths
                          ? `${data.destructionPeriodElecMonths} เดือน`
                          : renderValue(data?.destructionCycleElectronic)
                      }
                      disabled
                      style={disabledInputStyle}
                    />
                  </Col>
                </Row>
              </div>
            </div>

            {isActionVisible && (
              <div style={{ marginBottom: "32px" }}>
                <div
                  style={{
                    fontWeight: 500,
                    fontSize: "14px",
                    color: "#555",
                    marginBottom: "8px",
                  }}
                >
                  หมายเหตุ / ความคิดเห็นผู้อนุมัติ (ส่วนที่ต้องกรอกก่อนอนุมัติ/ตีกลับ)
                </div>
                <Input.TextArea
                  rows={4}
                  placeholder="กรุณาระบุความคิดเห็นประกอบการพิจารณา"
                  showCount
                  maxLength={2000}
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                  style={{ backgroundColor: "#fff", borderRadius: "8px" }}
                />
              </div>
            )}

            <div
              style={{
                display: "flex",
                justifyContent: "space-between",
                alignItems: "center",
                backgroundColor: "#fff",
                padding: "24px 0 0 0",
                borderTop: "1px solid #E8E8E8",
              }}
            >
              <div style={{ color: "#666", fontSize: "14px" }}>
                {isActionVisible
                  ? "ตรวจสอบข้อมูลครบถ้วนแล้วดำเนินการ"
                  : "เอกสารอยู่ในสถานะปัจจุบัน ไม่จำเป็นต้องดำเนินการพิจารณาอนุมัติ"}
              </div>

              <Space size="middle">
                {isActionVisible ? (
                  authorizedApprovalButtons.map((btn: ApprovalButtonConfig) => (
                    <Button
                      key={btn.key}
                      icon={btn.icon}
                      danger={btn.danger}
                      style={btn.style}
                      onClick={() => handleApprovalClick(btn.key)}
                    >
                      {btn.label}
                    </Button>
                  ))
                ) : (
                  <Button
                    onClick={() => (onBack ? onBack() : window.history.back())}
                    style={{
                      height: 42,
                      borderRadius: 6,
                      padding: "0 20px",
                      fontWeight: 500,
                    }}
                  >
                    ย้อนกลับ
                  </Button>
                )}
              </Space>
            </div>
          </>
        )}
      </div>

      {/* 4. นำ Component Popups มาวางด้านล่างสุด */}
      <ConfirmRejectPopup
        open={isRejectModalOpen}
        onCancel={() => setIsRejectModalOpen(false)}
        onConfirm={handleConfirmReject}
        isLoading={isSubmitting}
        documentDetails={{
          documentName: data?.documentName,
          department: data?.departMent || data?.department, 
          makerName: data?.makerName,
        }}
      />

      <ConfirmApprovePopup
        open={isApproveModalOpen}
        onCancel={() => setIsApproveModalOpen(false)}
        onConfirm={handleConfirmApprove}
        isLoading={isSubmitting}
        documentDetails={{
          documentName: data?.documentName,
          department: data?.departMent || data?.department,
          makerName: data?.makerName,
        }}
      />

      <ConfirmRollbackPopup
        open={isRollbackModalOpen}
        onCancel={() => setIsRollbackModalOpen(false)}
        onConfirm={handleConfirmRollback}
        isLoading={isSubmitting}
        documentDetails={{
          documentName: data?.documentName,
          department: data?.departMent || data?.department,
          makerName: data?.makerName,
        }}
      />
    </div>
  );
}