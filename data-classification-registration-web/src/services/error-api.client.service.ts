import dayjs from 'dayjs';
import Swal from 'sweetalert2';
import { clearStore } from '@/utils/clearStore';

// เช็คว่า 403 นี้คือ "session ถูกเตะ/หมดอายุ" (ต้องหลุดไป login) หรือ "ไม่มีสิทธิ์" (แค่แจ้งเตือน)
// ข้อความจากหลังบ้านที่บ่งชี้ session-kick: พูดถึง session / logout / เครื่องอื่น / active
function isSessionKicked(error: any): boolean {
	const msg =
		error?.body?.message ||
		error?.message ||
		error?.error?.body?.message ||
		error?.response?.data?.message ||
		'';
	const s = String(msg).toLowerCase();
	return (
		s.includes('session') ||
		s.includes('logout') ||
		s.includes('เครื่องอื่น') ||
		s.includes('active') ||
		s.includes('เข้าจาก')
	);
}

// หลุดออกไปหน้า login Auth2 (เคลียร์ token + แจ้งสาเหตุ)
function redirectToAuth2Login(reason: string) {
	clearStore();
	localStorage.setItem('msgError', reason);
	setTimeout(() => {
		window.location.href = '/auth2/login';
	});
}

export const aleartHandleError = async (error: any) => {
	console.log('error:', error);
	// MiddleApi โยนมาในรูป { status, title, errors, config:{url}, response:{url,status,data} }
	const status = error?.status ?? error?.error?.status ?? error?.response?.status;
	const body = error?.response?.data ?? error?.body ?? error?.error?.body ?? error;

	if (status === 401) {
		redirectToAuth2Login('Token หมดอายุ กรุณา login ใหม่อีกครั้ง');
		return;
	}

	if (status === 403) {
		// แยก: session-kick → หลุดไป login / ไม่มีสิทธิ์ → แค่แจ้งเตือน
		if (isSessionKicked(body)) {
			redirectToAuth2Login('เซสชันหมดอายุหรือเข้าจากที่อื่น กรุณา login ใหม่อีกครั้ง');
		} else {
			await alertAuthError(error);
		}
		return;
	}

	if (status === 404) {
		alertApiError(error);
		return;
	}

	alertApiError(error);
};
export const alertApiError = (errorBody: any) => {
	// รองรับทั้งโครงสร้างจาก MiddleApi (ชั้นเดียว: status / response.url / response.data)
	// และโครงสร้างซ้อน (error.error / error.body)
	const error =
		errorBody?.error && typeof errorBody.error === 'object'
			? errorBody.error
			: errorBody?.response
				? errorBody.response
				: errorBody;
	const status = errorBody?.status ?? error?.status ?? error?.error?.status ?? '-';
	const title = status === 404 ? 'เกิดข้อผิดพลาดในการเรียก API' : status === 403 ? 'ไม่อนุญาตเข้าถึง' : 'เกิดข้อผิดพลาด';
	const url = errorBody?.response?.url ?? errorBody?.config?.url ?? error?.url ?? '-';
	console.log('alertApiError AAAA:', error);

	function formatErrorMessages(errors?: any[]): string {
		if (!Array.isArray(errors) || errors.length === 0) {
			return '';
		}
		return errors.map((err) => err.message ?? JSON.stringify(err)).join(', ');
	}

	console.log('error?.body?.errors', error?.body?.errors);

	return Swal.fire({
		icon: 'warning',
		title: title,
		width: 600,
		confirmButtonText: 'Close',
		allowOutsideClick: false,
		html: `
    <div class="text-left">
     <h4>Error - ${status}</h4>
      <hr style="background-color: #ccc; height: 1px; border: 0;" />
      <div class="py-2 text-left" id="error-detail-display">
      <details style="max-height: 200px; overflow-y: auto; background-color:#f6f6f6; padding: 10px; border-radius: 5px;">
              <summary style="font-weight:bold; cursor:pointer;">รายละเอียด Error</summary>
              <pre style="font-size:13px; white-space: pre-wrap;">Detail : ${error?.body?.detail || JSON.stringify(error, null, 2)}</pre>
              <details style="max-height: 200px; overflow-y: auto; background-color:#f6f6f6; padding: 10px; border-radius: 5px;">
              <summary style="font-weight:bold; cursor:pointer;">Detail More</summary>
              <pre style="font-size:13px; white-space: pre-wrap;"> ${
				formatErrorMessages(error?.body?.errors) || JSON.stringify(error?.body || error, null, 2)
			}</pre>
            </details>
            </details>
      </div>
      <hr style="background-color: #ccc; height: 1px; border: 0;" />
      <div class="text-left" style="font-size:12px;">
        path : [${url}]<br/>
        time: [${dayjs().format()}]
      </div>
    </div>
      `
	});
};

export const alertAuthError = async (errorBody: any) => {
	const error = errorBody?.body ? errorBody?.body : errorBody?.error;
	const status = error?.error?.status || error?.status || '-';
	const title = status === 401 ? 'Token หมดอายุ' : status === 403 ? 'ไม่อนุญาตเข้าถึง' : 'เกิดข้อผิดพลาด';
	const message =
		status === 401 ? 'Token หมดอายุ กรุณา login ใหม่อีกครั้ง' : status === 403 ? 'คุณไม่มีสิทธิ์เข้าใช้งานระบบนี้' : error?.error?.message || '-';

	return Swal.fire({
		width: 600,
		confirmButtonText: 'Close',
		allowOutsideClick: false,
		icon: 'error',
		title: `${title} (${status})`,
		html: `
     <div style="text-align:center">
            <p style="font-size:14px;">${message}</p>
            <hr style="background-color: #ccc; height: 1px; border: 0;" />
            <details style="max-height: 200px; overflow-y: auto; background-color:#f6f6f6; padding: 10px; border-radius: 5px;">
              <summary style="font-weight:bold; cursor:pointer;">รายละเอียด Error</summary>
              <pre style="font-size:13px; white-space: pre-wrap;">${JSON.stringify(error?.body || error, null, 2)}</pre>
            </details>
            <hr style="background-color: #ccc; height: 1px; border: 0;" />
            <div style="font-size:12px; color:#555;">
                Path: ${error?.url || '-'} <br/>
                Time: ${dayjs().format('YYYY-MM-DD HH:mm:ss')}
            </div>
        </div>
      `
	});
};

export const alertApiErrorNetwork = (error: any) => {
	Swal.fire({
		width: 600,
		confirmButtonText: 'Close',
		allowOutsideClick: false,
		html: `
                    <div class="text-left">
                      <h4>Error - Network</h4>
                       <span style="font-size:14px;"> ${error?.code} -  ${error?.response?.status} :: ${error?.response?.statusText}</span>
                    </div>
                    <hr style="background-color: #ccc; height: 1px; border: 0;"/>
                    <div class="py-2 text-left" id="error-detail-display">
                    <div class="mb-2 p-3 bg-light bg-slate-200" style="min-height: 100px;max-height: 300px; overflow: scroll">
                     <pre> ${error?.response?.data?.message || error?.response?.data || error?.message || error || '-'}</pre>
                    </div>
                    </div>
                    <hr style="background-color: #ccc; height: 1px; border: 0;"/>
                    <div class="text-left" style="font-size:12px">
                          path : [${error?.config?.url || '-'}]</br>
                          time : [${dayjs().format()}]
                    </div>
            </div>
        `
	});
};
