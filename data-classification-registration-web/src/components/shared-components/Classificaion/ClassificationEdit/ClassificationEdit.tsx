"use client";
import { DeleteOutlined, LeftOutlined } from "@ant-design/icons";
import {
  Button,
  Col,
  Modal,
  message,
  Row,
  Select,
  Skeleton,
  Typography,
  Spin
} from "antd";
import { useRouter } from "next/navigation";
import React, { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { MiddleApi } from "@/services/middle.service";
import DataAccessForm from "../ClassificationCreate/DataAccessForm";
import DataDestructionForm from "../ClassificationCreate/DataDestructionForm";
import DataForm from "../ClassificationCreate/DataForm";
import DataStorageForm from "../ClassificationCreate/DataStorageForm";
import dayjs from "dayjs";

interface ClassificationEditProps {
  dataId: string;
  onBack: () => void;
}

export default function ClassificationEdit({
  dataId,
  onBack,
}: ClassificationEditProps) {
  const [currentStep, setCurrentStep] = useState<number>(1);
  const mainWrapperRef = useRef<HTMLDivElement>(null);
  const [submitting, setSubmitting] = useState<boolean>(false);
  const [loading, setLoading] = useState<boolean>(true);
  const [formData, setFormData] = useState<any>(null);

  const router = useRouter();
  useEffect(() => {
    mainWrapperRef.current?.scrollIntoView({
      behavior: "instant",
      block: "start",
    });
  }, [currentStep]);

  useEffect(() => {
    const fetchDetail = async () => {
      if (!dataId) return;
      setLoading(true);
      try {
        console.log(` [Edit Mode] ดึงข้อมูลจาก DB ID: ${dataId}`);
        const res = await MiddleApi(`/api/Registration/${dataId}`, {
          method: "GET",
        });

        if (res) {
          const actualData = res?.data?.data || res?.data || res?.result || res;

          const adaptPipe = (str: string) =>
            !str || str === "-" ? "-" : str.includes("|") ? str : `${str} | -`;
          const adaptArrow = (str: string) =>
            !str || str === "-"
              ? "-"
              : str.includes("->")
                ? str
                : `${str} -> -`;

          const isHardCopyActive = !!(
            actualData.storageLocationHardCopy &&
            actualData.storageLocationHardCopy !== "-"
          );
          const isElectronicActive = !!(
            actualData.storageLocationElectronic &&
            actualData.storageLocationElectronic !== "-"
          );

          let parsedDate = actualData.documentDate || actualData.DocumentDate;
          if (
            parsedDate &&
            typeof parsedDate === "object" &&
            parsedDate.$date
          ) {
            parsedDate = parsedDate.$date;
          }

          const formattedData = {
            ...actualData,
            documentDate: parsedDate,
            DocumentDate: parsedDate,

            isHardCopy: isHardCopyActive,
            isElectronic: isElectronicActive,
            purpose:
              actualData.purPose ||
              actualData.purpose ||
              actualData.Purpose ||
              "",
            hasCopy: actualData.hasCopies || actualData.HasCopies || "No",
            department:
              actualData.departMent ||
              actualData.department ||
              actualData.DepartMent,
            electronicDatabaseSystem:
              actualData.storageSystemsCmdb &&
                actualData.storageSystemsCmdb.length > 0 &&
                actualData.storageSystemsCmdb[0] !== "-"
                ? actualData.storageSystemsCmdb[0]
                : undefined,

            accessMeasureHardCopy: adaptPipe(
              actualData.accessMeasureHardCopy ||
              actualData.AccessMeasureHardCopy,
            ),
            accessMeasureElectronic: adaptPipe(
              actualData.accessMeasureElectronic ||
              actualData.AccessMeasureElectronic,
            ),
            internalForwardHardCopy: adaptArrow(
              actualData.internalForwardHardCopy ||
              actualData.InternalForwardHardCopy,
            ),
            internalForwardElectronic: adaptArrow(
              actualData.internalForwardElectronic ||
              actualData.InternalForwardElectronic,
            ),

            hardCopyDestroyMethod:
              actualData.destructionMethodHardCopy ||
              actualData.DestructionMethodHardCopy ||
              "",
            electronicDestroyMethod:
              actualData.destructionMethodElectronic ||
              actualData.DestructionMethodElectronic ||
              "",
            hardCopyDestroyCycle:
              actualData.destructionPeriodHardMonths ||
              actualData.DestructionPeriodHardMonths ||
              actualData.destructionCycleHardCopy ||
              actualData.DestructionCycleHardCopy ||
              "",
            electronicDestroyCycle:
              actualData.destructionPeriodElecMonths ||
              actualData.DestructionPeriodElecMonths ||
              actualData.destructionCycleElectronic ||
              actualData.DestructionCycleElectronic ||
              "",
            destructionPeriodHardMonths:
              actualData.destructionPeriodHardMonths ||
              actualData.DestructionPeriodHardMonths ||
              null,
            destructionPeriodElecMonths:
              actualData.destructionPeriodElecMonths ||
              actualData.DestructionPeriodElecMonths ||
              null,
          };

          console.log("ข้อมูลที่แปลงร่างเพื่อปลดล็อกฟอร์ม:", formattedData);
          setFormData(formattedData);
        }
      } catch (error) {
        console.error("Fetch Detail Error:", error);
        message.error("ไม่สามารถโหลดข้อมูลจากระบบเซิร์ฟเวอร์ได้");
      } finally {
        setLoading(false);
      }
    };

    fetchDetail();
  }, [dataId]);

  const handleNextStep = (stepValues: any) => {
    setFormData((prev: any) => ({ ...prev, ...stepValues }));
    setCurrentStep((prev) => prev + 1);
  };

  const handleBackStep = () => {
    setCurrentStep((prev) => prev - 1);
  };

  const handleFinalSubmit = async (
    finalStepValues: any,
    isDraft: boolean = false,
  ) => {
    setSubmitting(true);
    const finalPayload = { ...formData, ...finalStepValues };

    if (finalPayload.Status) delete finalPayload.Status;
    if (finalPayload.status) delete finalPayload.status;

    const discloseHardCopy =
      finalPayload.externalDiscloseHardCopy === "Yes" ||
        finalPayload.isDisclosedExternallyHardCopy === "Yes"
        ? "Yes"
        : "No";
    const discloseElectronic =
      finalPayload.externalDiscloseElectronic === "Yes" ||
        finalPayload.isDisclosedExternallyElectronic === "Yes"
        ? "Yes"
        : "No";

    const isEditMode =
      typeof dataId !== "undefined" && dataId !== null && dataId !== "";

    const loggedUser = (() => {
      try {
        const raw = localStorage.getItem("auth2_user");
        return raw ? JSON.parse(raw) : null;
      } catch {
        return null;
      }
    })();
    const loginUserName = loggedUser?.name || loggedUser?.username || "";
    const loginUserCode = loggedUser?.username || "";
    const loginUserDept = loggedUser?.departmentCode || loggedUser?.department || loggedUser?.DepartMent || "";

    if (!isDraft) {
      const missingFields = [];
      if (!finalPayload.documentName) missingFields.push("ชื่อเอกสาร");
      if (!finalPayload.classificationLevel && !finalPayload.classification)
        missingFields.push("การจัดชั้นของเอกสาร");
      if (!finalPayload.classificationReason && !finalPayload.reason)
        missingFields.push("เหตุผลในการกำหนดชั้น");
      if (!finalPayload.dataRole && !finalPayload.selectedRole)
        missingFields.push("บทบาทและความรับผิดชอบ");

      if (missingFields.length > 0) {
        message.error(
          `ไม่สามารถบันทึกข้อมูลได้ กรุณากรอกข้อมูลต่อไปนี้ให้ครบ: ${missingFields.join(", ")}`,
        );
        setSubmitting(false);
        return;
      }
    }

    const targetStatus = isDraft ? "MA01" : "CK01";

    let finalDocumentDate = new Date().toISOString();
    const rawDate = finalPayload.documentDate || finalPayload.DocumentDate || formData.documentDate || formData.DocumentDate;

    if (rawDate) {
      let d = dayjs(rawDate);
      if (d.isValid()) {
        const y = d.year();
        if (y < 2000 && y >= 1400) {
          d = d.add(543, 'year');
        }
        else if (y > 2500) {
          d = d.subtract(543, 'year');
        }
        finalDocumentDate = d.toISOString();
      }
    }

    const dbPayload = {
      Id: dataId || finalPayload.id || finalPayload.Id,
      _id: dataId || finalPayload._id,
      DepartMent: loginUserDept || finalPayload.department || finalPayload.DepartMent || "",

      RopaId: isEditMode
        ? finalPayload.ropaId || finalPayload.RopaId
        : finalPayload.ropaId && finalPayload.ropaId !== ""
          ? finalPayload.ropaId
          : `ROPA-2026-${Date.now().toString().slice(-6)}`,

      MakerCode:
        finalPayload.makerCode || finalPayload.MakerCode || loginUserCode || "",
      LoginName:
        finalPayload.loginName || finalPayload.MakerName || loginUserName,

      DocumentName: finalPayload.documentName || "",
      DocumentType: finalPayload.documentType || "",
      HasCopies: finalPayload.hasCopies || finalPayload.hasCopy || "",
      DataDescription:
        finalPayload.dataDescription || finalPayload.documentDetail || "",
      Purpose: finalPayload.purPose || finalPayload.purpose || "",
      ClassificationLevel:
        finalPayload.classificationLevel || finalPayload.classification || "",
      ClassificationReason:
        finalPayload.classificationReason || finalPayload.reason || "",
      DataRole: finalPayload.dataRole || finalPayload.selectedRole || "",

      Status: targetStatus,
      status: targetStatus,
      StatusCode: targetStatus,
      ValidateStatus: targetStatus,
      validateStatus: targetStatus,

      AssociatedOwnerDept:
        finalPayload.selectedRole === "Data User"
          ? [finalPayload.dataOwnerName || ""]
          : [""],

      AcquisitionMethod:
        finalPayload.acquisitionMethod || finalPayload.methodObtained || "",

      SourceFrom:
        finalPayload.sourceFrom ||
        finalPayload.departmentName ||
        finalPayload.systemCmdb ||
        "",

      StorageLocationHardCopy: finalPayload.isHardCopy
        ? finalPayload.hardCopyLocation || ""
        : "",
      StorageLocationElectronic: finalPayload.isElectronic
        ? finalPayload.electronicLocation || ""
        : "",
      StorageSystemsCmdb:
        finalPayload.isElectronic && finalPayload.electronicDatabaseSystem
          ? [finalPayload.electronicDatabaseSystem]
          : [""],
      storageSystemsCmdb:
        finalPayload.isElectronic && finalPayload.electronicDatabaseSystem
          ? [finalPayload.electronicDatabaseSystem]
          : [""],

      StorageMethodHardCopy:
        finalPayload.isHardCopy && finalPayload.hardCopyMethod
          ? finalPayload.hardCopyMethod
          : "",
      StorageMethodElectronic:
        finalPayload.isElectronic && finalPayload.electronicMethod
          ? finalPayload.electronicMethod
          : "",

      RetentionPeriodHardCopy:
        finalPayload.isHardCopy && finalPayload.hardCopyDuration
          ? Number(finalPayload.hardCopyDuration) || 0
          : 0,
      retentionPeriodHardCopy:
        finalPayload.isHardCopy && finalPayload.hardCopyDuration
          ? Number(finalPayload.hardCopyDuration) || 0
          : 0,

      RetentionPeriodElectronic:
        finalPayload.isElectronic && finalPayload.electronicDuration
          ? Number(finalPayload.electronicDuration) || 0
          : 0,
      retentionPeriodElectronic:
        finalPayload.isElectronic && finalPayload.electronicDuration
          ? Number(finalPayload.electronicDuration) || 0
          : 0,

      CopyDetailHardCopy:
        finalPayload.isHardCopy && finalPayload.hardCopyCopyDetail
          ? finalPayload.hardCopyCopyDetail
          : "",
      CopyDetailElectronic:
        finalPayload.isElectronic && finalPayload.electronicCopyDetail
          ? finalPayload.electronicCopyDetail
          : "",

      DestructionMethodHardCopy: finalPayload.hardCopyDestroyMethod || "",
      DestructionMethodElectronic: finalPayload.electronicDestroyMethod || "",
      DestructionCycleHardCopy: finalPayload.hardCopyDestroyCycle || "",
      DestructionCycleElectronic: finalPayload.electronicDestroyCycle || "",

      DestructionPeriodHardMonths: finalPayload.destructionPeriodHardMonths ? Number(finalPayload.destructionPeriodHardMonths) : null,
      destructionPeriodHardMonths: finalPayload.destructionPeriodHardMonths ? Number(finalPayload.destructionPeriodHardMonths) : null,
      DestructionPeriodElecMonths: finalPayload.destructionPeriodElecMonths ? Number(finalPayload.destructionPeriodElecMonths) : null,
      destructionPeriodElecMonths: finalPayload.destructionPeriodElecMonths ? Number(finalPayload.destructionPeriodElecMonths) : null,

      AccessMeasureHardCopy:
        finalPayload.isHardCopy && finalPayload.hardCopyAccessWho
          ? `${finalPayload.hardCopyAccessWho} | ${finalPayload.hardCopyAccessTimeLimit || ""}`.trim()
          : "",
      AccessMeasureElectronic:
        finalPayload.isElectronic && finalPayload.electronicAccessWho
          ? `${finalPayload.electronicAccessWho} | ${finalPayload.electronicAccessTimeLimit || ""}`.trim()
          : "",
      InternalForwardHardCopy:
        finalPayload.hardCopyForwardWhether
          ? `Y -> ${finalPayload.hardCopyForwardToWho || ""}`.trim()
          : "N",
      InternalForwardElectronic:
        finalPayload.electronicForwardWhether
          ? `Y -> ${finalPayload.electronicForwardToWho || ""}`.trim()
          : "N",
      IsDisclosedExternallyHardCopy: discloseHardCopy,
      IsDisclosedExternallyElectronic: discloseElectronic,
      ExternalReceiverName:
        finalPayload.externalOrgName || finalPayload.externalReceiverName || "",
      DisclosurePurpose:
        finalPayload.externalPurpose || finalPayload.disclosurePurpose || "",
      DisclosureChannel:
        finalPayload.externalChannel || finalPayload.disclosureChannel || "",
      DisclosureEmailSender:
        finalPayload.externalSenderEmail ||
        finalPayload.disclosureEmailSender ||
        "",

      DocumentDate: finalDocumentDate,
      documentDate: finalDocumentDate,
    };

    try {
      const apiUrl = isEditMode
        ? `/api/Registration/EditSaveDataClass/${dataId}`
        : "/api/Registration/RegisterData";

      const httpMethod = "POST";

      console.log(
        ` [MiddleApi] ส่งข้อมูลหลัก [Mode: ${isDraft ? "Draft" : "Submit"}] [Method: ${httpMethod}] URL: ${apiUrl}`,
      );
      console.log(` [MiddleApi] Request body ที่จะส่ง:`, JSON.stringify(dbPayload, null, 2));

      const res = await MiddleApi(apiUrl, {
        method: httpMethod,
        headers: {
          "Content-Type": "application/json",
          Accept: "application/json",
        },
        body: JSON.stringify(dbPayload),
      });

      console.log(` [MiddleApi] Response จากหลังบ้าน (จังหวะที่ 1):`, JSON.stringify(res, null, 2));

      if (res && (res.status === 400 || res.status === 415 || res.errors)) {
        const backendMsg =
          res.title || res.message || (res.errors && JSON.stringify(res.errors));
        console.error(` [MiddleApi] หลังบ้านคืนผิดพลาด:`, JSON.stringify(res, null, 2));
        throw new Error(backendMsg || "ข้อมูลไม่ผ่านเงื่อนไข Validation ของหลังบ้าน");
      }

      const savedRecordId =
        dataId || res?.id || res?.Id || res?.data?.id || res?.data?.Id;

      if (!savedRecordId) {
        throw new Error("ไม่สามารถดึง ID ของข้อมูลที่บันทึกได้");
      }

      if (isDraft) {
        message.success("บันทึกแบบร่าง (Draft) สำเร็จ สถานะเป็น MA01");
      } else {
        console.log(` [MiddleApi] ยิงคำสั่งส่งตรวจสอบ (CK01) ไปที่ ID: ${savedRecordId}`);

        const submitRes = await MiddleApi(
          `/api/Registration/SendToCheckerWithNotification/${savedRecordId}`,
          {
            method: "POST",
            headers: {
              "Content-Type": "application/json",
              Accept: "application/json",
            }
          }
        );

        console.log(` [MiddleApi] Response จังหวะที่ 2 (ส่งตรวจ):`, submitRes);

        if (submitRes && (submitRes.status === 400 || submitRes.errors)) {
          const errorMsg = submitRes.title || submitRes.message || "ส่งตรวจสอบล้มเหลว";
          throw new Error(`บันทึกข้อมูลสำเร็จ แต่ไม่สามารถส่งตรวจได้: ${errorMsg}`);
        }

        message.success("บันทึกข้อมูลและส่งตรวจสำเร็จ สถานะเป็น CK01");
      }
      setTimeout(() => {
        window.location.href = "/applications/classification";
      }, 1200);

    } catch (error: any) {
      console.error("เกิดข้อผิดพลาดในระบบ:", error);
      message.error(error?.message || "ไม่สามารถประมวลผลข้อมูลได้ กรุณาลองใหม่อีกครั้ง");
    } finally {
      setSubmitting(false);
    }
  };

  const handleIntermediateSaveDraft = (stepValues: any) => {
    setFormData((prev: any) => {
      const updatedData = { ...prev, ...stepValues };
      handleFinalSubmit(updatedData, true);
      return updatedData;
    });
  };

  return (
    <div
      ref={mainWrapperRef}
      style={{
        backgroundColor: "#f4f6f9",
        minHeight: "100vh",
        padding: "40px 20px",
        fontFamily: "sans-serif",
      }}
    >
      <div
        style={{
          maxWidth: "1000px",
          margin: "0 auto",
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          marginBottom: "30px",
        }}
      >
        <Link
          href="/applications/classification"
          style={{ textDecoration: "none" }}
        >
          <button
            style={{
              background: "none",
              border: "none",
              color: "#0052cc",
              cursor: "pointer",
              fontWeight: "bold",
              fontSize: "16px",
            }}
          >
            &lt; ออกจากหน้านี้
          </button>
        </Link>
        <h2 style={{ margin: 0, fontSize: "24px", color: "#333" }}>
          การจำแนกข้อมูล
        </h2>
        <div style={{ width: "100px" }}></div>
      </div>

      <div style={{ maxWidth: "600px", margin: "0 auto 30px auto" }}>
        <div
          style={{
            display: "grid",
            gridTemplateColumns: "auto 1fr auto 1fr auto 1fr auto",
            alignItems: "center",
            position: "relative",
          }}
        >
          <div
            style={{
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              position: "relative",
              width: "32px",
            }}
          >
            <div
              style={{
                width: "32px",
                height: "32px",
                borderRadius: "50%",
                backgroundColor: currentStep >= 1 ? "#0033aa" : "#ccc",
                color: "#fff",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontWeight: "bold",
                zIndex: 2,
              }}
            >
              1
            </div>
            <span
              style={{
                position: "absolute",
                top: "38px",
                whiteSpace: "nowrap",
                fontSize: "12px",
                color: currentStep >= 1 ? "#0033aa" : "#777",
              }}
            >
              ข้อมูล
            </span>
          </div>
          <div
            style={{
              height: "2px",
              backgroundColor: "#ccc",
              position: "relative",
              zIndex: 1,
            }}
          >
            <div
              style={{
                position: "absolute",
                top: 0,
                left: 0,
                bottom: 0,
                width: currentStep >= 2 ? "100%" : "0%",
                backgroundColor: "#0033aa",
              }}
            ></div>
          </div>
          <div
            style={{
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              position: "relative",
              width: "32px",
            }}
          >
            <div
              style={{
                width: "32px",
                height: "32px",
                borderRadius: "50%",
                backgroundColor: currentStep >= 2 ? "#0033aa" : "#ccc",
                color: "#fff",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontWeight: "bold",
                zIndex: 2,
              }}
            >
              2
            </div>
            <span
              style={{
                position: "absolute",
                top: "38px",
                whiteSpace: "nowrap",
                fontSize: "12px",
                color: currentStep >= 2 ? "#0033aa" : "#777",
              }}
            >
              การจัดการเอกสาร
            </span>
          </div>
          <div
            style={{
              height: "2px",
              backgroundColor: "#ccc",
              position: "relative",
              zIndex: 1,
            }}
          >
            <div
              style={{
                position: "absolute",
                top: 0,
                left: 0,
                bottom: 0,
                width: currentStep >= 3 ? "100%" : "0%",
                backgroundColor: "#0033aa",
              }}
            ></div>
          </div>
          <div
            style={{
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              position: "relative",
              width: "32px",
            }}
          >
            <div
              style={{
                width: "32px",
                height: "32px",
                borderRadius: "50%",
                backgroundColor: currentStep >= 3 ? "#0033aa" : "#ccc",
                color: "#fff",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontWeight: "bold",
                zIndex: 2,
              }}
            >
              3
            </div>
            <span
              style={{
                position: "absolute",
                top: "38px",
                whiteSpace: "nowrap",
                fontSize: "12px",
                color: currentStep >= 3 ? "#0033aa" : "#777",
              }}
            >
              การเผยแพร่ข้อมูล
            </span>
          </div>
          <div
            style={{
              height: "2px",
              backgroundColor: "#ccc",
              position: "relative",
              zIndex: 1,
            }}
          >
            <div
              style={{
                position: "absolute",
                top: 0,
                left: 0,
                bottom: 0,
                width: currentStep >= 4 ? "100%" : "0%",
                backgroundColor: "#0033aa",
              }}
            ></div>
          </div>
          <div
            style={{
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              position: "relative",
              width: "32px",
            }}
          >
            <div
              style={{
                width: "32px",
                height: "32px",
                borderRadius: "50%",
                backgroundColor: currentStep >= 4 ? "#0033aa" : "#ccc",
                color: "#fff",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontWeight: "bold",
                zIndex: 2,
              }}
            >
              4
            </div>
            <span
              style={{
                position: "absolute",
                top: "38px",
                whiteSpace: "nowrap",
                fontSize: "12px",
                color: currentStep >= 4 ? "#0033aa" : "#777",
              }}
            >
              การทำลายข้อมูล
            </span>
          </div>
        </div>
        <div style={{ height: "25px" }}></div>
      </div>

      <div style={{ maxWidth: "1000px", margin: "0 auto" }}>
        {loading ? (
          <div style={{ display: "flex", justifyContent: "center", alignItems: "center", minHeight: "300px" }}>
            <Spin size="large" description="กำลังโหลดข้อมูล..." />
          </div>
        ) : (
          <>
            {currentStep === 1 && (
              <DataForm
                dataId={dataId}
                onNext={handleNextStep}
                onSaveDraft={handleIntermediateSaveDraft}
                initialValues={formData}
                loading={submitting}
              />
            )}
            {currentStep === 2 && (
              <DataStorageForm
                dataId={dataId}
                onNext={handleNextStep}
                onBack={handleBackStep}
                onSaveDraft={handleIntermediateSaveDraft}
                initialValues={formData}
                loading={submitting}
              />
            )}
            {currentStep === 3 && (
              <DataAccessForm
                dataId={dataId}
                onNext={handleNextStep}
                onBack={handleBackStep}
                onSaveDraft={handleIntermediateSaveDraft}
                initialValues={formData}
                loading={submitting}
              />
            )}
            {currentStep === 4 && (
              <DataDestructionForm
                dataId={dataId}
                onSubmit={(values) => handleFinalSubmit(values, false)}
                onSaveDraft={(values) => handleFinalSubmit(values, true)}
                onBack={handleBackStep}
                initialValues={formData}
                loading={submitting}
              />
            )}
          </>
        )}
      </div>
    </div>
  );
}