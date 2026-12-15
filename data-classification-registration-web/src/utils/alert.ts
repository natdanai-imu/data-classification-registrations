import Swal from "sweetalert2";

const AlertSuccess = (text: string, confirmText?: string) => {
  return notify({
    icon: 'success',
    html: '<strong>' + text + '</strong>',
    confirmButtonText: confirmText || 'Close'
  });
}

const AlertError = (text: string, confirmText?: string) => {
  return notify({
    icon: 'error',
    html: '<strong>' + text + '</strong>',
    confirmButtonText: confirmText || 'Close'
  });
}

const AlertWarning = (text: string) => {
  return notify({
    icon: 'warning',
    html: '<strong>' + text + '</strong>'
  });
}

const AlertInfo = (text: string) => {
  return notify({
    icon: 'info',
    html: '<strong>' + text + '</strong>',
  });
}

const AlertQuestion = (text: string, isDanger?: boolean, confirmText?: string,  cancelText?: string) => {
  return notify({
    icon: 'question',
    showConfirmButton: true,
    confirmButtonText: confirmText || 'ยืนยัน',
    cancelButtonText: cancelText || 'ยกเลิก',
    showCancelButton: true,
    reverseButtons: true,
    allowEscapeKey: false,
    cancelButtonColor: '#fff',
    confirmButtonColor: isDanger ? '#ff4d4f' : '#0d46b5',
    html: '<strong>' + text + '</strong>'
  });
}

const notify = (options: any) => {
  return Swal.fire(Object.assign({
    confirmButtonColor: options.confirmButtonColor || '#0d46b5',
    allowOutsideClick: false,
    customClass: {
      confirmButton: 'font-weight-bold border',
      cancelButton: 'font-weight-bold border  text-primary'
    },
    confirmButtonText: options.confirmButtonText ? '<b>' + options.confirmButtonText + '</b>' : '<strong>Confirm</strong>',
    cancelButtonText: options.cancelButtonText ? '<b>' + options.cancelButtonText + '</b>' : '<strong>Cancel</strong>',
  }, options));
}

export { AlertSuccess, AlertError, AlertWarning, AlertInfo, AlertQuestion };