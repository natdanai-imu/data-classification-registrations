"use server";
import { type NextRequest, NextResponse } from "next/server";
import { Agent } from "undici";

type FetchWithDispatcherOptions = RequestInit & { dispatcher?: any };

export async function GET(req: NextRequest) {
  return proxyRequest(req);
}

export async function POST(req: NextRequest) {
  return proxyRequest(req);
}

export async function PUT(req: NextRequest) {
  return proxyRequest(req);
}

export async function DELETE(req: NextRequest) {
  return proxyRequest(req);
}

async function proxyRequest(req: NextRequest) {
  try {
    const agent = new Agent({
      connect: {
        rejectUnauthorized: false, // <-- สำหรับ dev/test เท่านั้น
      },
    });

    const path = req.nextUrl.pathname;
    const externalUrl = `${process.env.NEXT_PUBLIC_BASE_URL_API}${path}`;
    const authHeader = req.headers.get("Authorization");

    const contentType = req.headers.get("content-type") || "";
    const isMultipart = contentType.toLowerCase().includes("multipart/form-data");

    let body: any;
    let forwardHeaders: Record<string, string> = {
      Authorization: authHeader ?? "",
    };

    if (["POST", "PUT", "PATCH"].includes(req.method || "")) {
      if (isMultipart) {
        // ส่ง FormData ต่อแบบเดิม (undici จัดการ boundary ให้) — ห้ามอ่านเป็น text เด็ดขาด
        body = await req.formData();
        // ไม่ส่ง Content-Type มาเอง เพื่อให้ browser/undici กำหนด boundary ใหม่
      } else {
        body = await req.text();
        forwardHeaders["Content-Type"] = contentType;
      }
    } else {
      if (contentType) forwardHeaders["Content-Type"] = contentType;
    }

    const options: FetchWithDispatcherOptions = {
      method: req.method,
      dispatcher: agent,
      headers: forwardHeaders,
      body,
    };

    const res = await fetch(externalUrl, options);

    //  HANDLE ERROR จาก external API
    if (!res.ok) {
      const errorText = await res.text().catch(() => "");

      let externalErrorBody: any = null;
      try {
        externalErrorBody = JSON.parse(errorText);
      } catch {
        externalErrorBody = errorText;
      }

      const resError = {
        status: res.status,
        statusText: res.statusText,
        url: externalUrl,
        body: externalErrorBody,
      };

      throw new Error(JSON.stringify(resError));
    }

    const text = await res.text();
    let data: any = null;
    try {
      data = text ? JSON.parse(text) : null;
    } catch {
      // Backend บาง endpoint คืน plain text (เช่น "pass") ไม่ใช่ JSON — เก็บ raw text แทน
      data = text;
    }

    return NextResponse.json({
      sentAuth: authHeader,
      success: true,
      data,
    });
  } catch (error: any) {
    console.log("----> RAW ERROR:", error);

    let errorInfo: any = null;

    // พยายาม parse error.message เป็น JSON
    try {
      errorInfo = JSON.parse(error.message);
    } catch {
      errorInfo = { message: error.message || "Unknown error" };
    }

    console.log("---> parsed errorInfo:", errorInfo);

    // ส่งกลับเฉพาะข้อมูลจาก external API
    return NextResponse.json(
      {
        success: false,
        error: errorInfo,
      },
      {
        status: errorInfo?.status || 500,
      },
    );
  }
}
