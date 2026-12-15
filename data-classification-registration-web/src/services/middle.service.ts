"use client";
import dayjs from "dayjs";
import Swal from "sweetalert2";
import { getExternalToken } from "@/services/auth2.service";
import { aleartHandleError } from "@/services/error-api.client.service";
import { getOidc } from "@/services/getOidc.service";
import { clearStore } from "@/utils/clearStore";

export const MiddleApi = async (
  url: string,
  options?: {
    method?: "GET" | "POST" | "PUT" | "DELETE";
    body?: any;
    headers?: Record<string, string>;
  },
) => {
  try {
    console.log("options?.body:", options?.body);
    const oidc: any = getOidc();

    let finalBody;

    if (options?.body && options.method !== "GET") {
      if (
        typeof options.body === "string" ||
        options.body instanceof FormData ||
        options.body instanceof URLSearchParams
      ) {
        finalBody = options.body;
      } else {
        finalBody = JSON.stringify(options.body);
      }
    }

    const defaultHeaders: Record<string, string> = {
      Accept: "application/json",
    };

    if (!(options?.body instanceof FormData)) {
      defaultHeaders["Content-Type"] = "application/json";
    }

    if (oidc) {
      try {
        const parsed = JSON.parse(oidc);
        if (parsed?.access_token) {
          defaultHeaders["Authorization"] = `Bearer ${parsed.access_token}`;
        }
      } catch (e) {
        console.error("Token parse error:", e);
      }
    } else {
      // ไม่มี OIDC token (login ผ่าน Auth2) → ใช้ token จาก auth2_token
      const auth2Token = getExternalToken();
      if (auth2Token) {
        defaultHeaders["Authorization"] = `Bearer ${auth2Token}`;
      }
    }

    const res = await fetch(url ?? "", {
      method: options?.method ?? "GET",
      headers: {
        ...defaultHeaders,
        ...options?.headers,
      },
      body: finalBody,
    });

    if (!res.ok) {
      let errorJson;
      try {
        errorJson = await res.json();
      } catch {
        errorJson = { title: `เซิร์ฟเวอร์ขัดข้อง (Status: ${res.status})` };
      }

      console.error(`[API Error ${res.status}]:`, errorJson);

      const secureErrorObject = {
        status: res.status,
        title:
          errorJson?.title ||
          errorJson?.Message ||
          "เกิดข้อผิดพลาดในการตรวจสอบข้อมูล",
        errors: errorJson?.errors,
        config: { url: url },
        response: { url: url, status: res.status, data: errorJson },
      };

      aleartHandleError(secureErrorObject);
      throw secureErrorObject;
    }

    const json = await res.json();

    if (json.success || json.success === undefined) {
      return json;
    } else {
      const secureErrorObject = {
        ...json,
        config: { url: url },
        response: { url: url, data: json },
      };
      aleartHandleError(secureErrorObject);
      throw secureErrorObject;
    }
  } catch (err: any) {
    return err;
  }
};
