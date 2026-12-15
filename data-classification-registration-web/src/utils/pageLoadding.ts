import Swal from "sweetalert2";
let isLoading = false;

export const openLoadding = (tip?: string) => {
    // isLoading = true;
    // setTimeout(() => {
    //     if(isLoading) {
    Swal.fire({
        html: '<div class="ant-spin ant-spin-spinning ant-spin-lg ant-spin-show-text text-primary"><i nz-icon="" nztype="loading" style="font-size: 40px;margin-bottom: 10px;" class="anticon anticon-loading ng-star-inserted"><svg viewBox="0 0 1024 1024" fill="currentColor" width="1em" height="1em" data-icon="loading" aria-hidden="true" class="anticon-spin"><path d="M988 548c-19.9 0-36-16.1-36-36 0-59.4-11.6-117-34.6-171.3a440.45 440.45 0 00-94.3-139.9 437.71 437.71 0 00-139.9-94.3C629 83.6 571.4 72 512 72c-19.9 0-36-16.1-36-36s16.1-36 36-36c69.1 0 136.2 13.5 199.3 40.3C772.3 66 827 103 874 150c47 47 83.9 101.8 109.7 162.7 26.7 63.1 40.2 130.2 40.2 199.3.1 19.9-16 36-35.9 36z"></path></svg></i><div class="ant-spin-text ng-star-inserted">' + (tip || 'Loading') + '..</div></div>',
        showCloseButton: false,
        showCancelButton: false,
        showConfirmButton: false,
        showClass: { popup: "swal2-noanimation", backdrop: "swal2-noanimation", icon: "swal2-noanimation" },
        hideClass: { popup: '', },
        background: 'none',
        backdrop: `rgba(250, 250, 250, 0.65)`,
        grow: 'fullscreen'
    });
    //     }
    // }, 300);
}

export const openLoaddingFullScreen = (tip?: string) => {
    Swal.fire({
        html: `
  <div style="
    display: flex;
    align-items: center;
    justify-content: center;
    flex-direction: column;
    width: 100%;
    height: 100%;
    min-height: 250px; /* ปรับได้ตามขนาด grid */
    text-align: center;
  ">
    <div class="ant-spin ant-spin-spinning ant-spin-lg ant-spin-show-text text-primary">
      <svg xmlns="http://www.w3.org/2000/svg" width="2em" height="2em" viewBox="0 0 24 24" style="margin-left: 50px">
        <path fill="currentColor" d="M12,4a8,8,0,0,1,7.89,6.7A1.53,1.53,0,0,0,21.38,12h0a1.5,1.5,0,0,0,1.48-1.75,11,11,0,0,0-21.72,0A1.5,1.5,0,0,0,2.62,12h0a1.53,1.53,0,0,0,1.49-1.3A8,8,0,0,1,12,4Z">
          <animateTransform attributeName="transform" dur="0.75s" repeatCount="indefinite" type="rotate" values="0 12 12;360 12 12"/>
        </path>
      </svg>
      <div class="ant-spin-text" style="font-size: 18px; margin-top: 10px; color: #0033a0;">
        ${tip || 'Master Loading'}..
      </div>
    </div>
  </div>
`,
        showCloseButton: false,
        showCancelButton: false,
        showConfirmButton: false,
        showClass: { popup: "swal2-noanimation", backdrop: "swal2-noanimation", icon: "swal2-noanimation" },
        hideClass: { popup: '', },
        background: 'none',
        backdrop: `rgba(250, 250, 250, 0.65)`,
        grow: 'fullscreen'
    });
}


export const closeLoadding = () => {
    isLoading = false;
    Swal.close();
    // if (isLoading) {
    //     setTimeout(() => {
    //         // isLoading = false;
    //         Swal.close();
    //     }, 300);
    // } else {
    //     // isLoading = false;
    //     Swal.close();
    // }
}

export const openLoadingLogout = (tip?: string) => {
    Swal.fire({
        html: '<div class="ant-spin ant-spin-spinning ant-spin-lg ant-spin-show-text text-primary"> <i nz - icon="" nztype = "loading" style="font-size: 40px;margin-bottom: 10px;" class= "anticon anticon-loading ng-star-inserted" > <svg viewBox="0 0 1024 1024" fill = "currentColor" width="1em" height="1em" data- icon="loading" aria - hidden="true" class= "anticon-spin" > <path d="M988 548c-19.9 0-36-16.1-36-36 0-59.4-11.6-117-34.6-171.3a440.45 440.45 0 00-94.3-139.9 437.71 437.71 0 00-139.9-94.3C629 83.6 571.4 72 512 72c-19.9 0-36-16.1-36-36s16.1-36 36-36c69.1 0 136.2 13.5 199.3 40.3C772.3 66 827 103 874 150c47 47 83.9 101.8 109.7 162.7 26.7 63.1 40.2 130.2 40.2 199.3.1 19.9-16 36-35.9 36z" > </path></svg > </i><div class="ant-spin-text ng-star-inserted">' + (tip || 'Loading') + '..</div > </div>',
        showCloseButton: false,
        showCancelButton: false,
        showConfirmButton: false,
        showClass: { popup: "swal2-noanimation", backdrop: "swal2-noanimation", icon: "swal2-noanimation" },
        hideClass: { popup: '', },
        background: '#fff',
        backdrop: `rgba(250, 250, 250, 1)`,
        grow: 'fullscreen'
    });
}

export const openLoaddingAuth = (tip?: string) => {
    Swal.fire({
        html: '<div class="ant-spin ant-spin-spinning ant-spin-lg ant-spin-show-text text-primary" style="padding-top: 40vh">' +
          '<svg xmlns="http://www.w3.org/2000/svg" width="2em" height="2em" viewBox="0 0 24 24"><path fill="currentColor" d="M12,4a8,8,0,0,1,7.89,6.7A1.53,1.53,0,0,0,21.38,12h0a1.5,1.5,0,0,0,1.48-1.75,11,11,0,0,0-21.72,0A1.5,1.5,0,0,0,2.62,12h0a1.53,1.53,0,0,0,1.49-1.3A8,8,0,0,1,12,4Z"><animateTransform attributeName="transform" dur="0.75s" repeatCount="indefinite" type="rotate" values="0 12 12;360 12 12"/></path></svg>' +
          '<div class="ant-spin-text ng-star-inserted"  style="font-size: 18px;margin-top: 10px;">' + (tip || 'Loading') + '..</div></div>',
        showCloseButton: false,
        showCancelButton: false,
        showConfirmButton: false,
        showClass: {popup: "swal2-noanimation", backdrop: "swal2-noanimation", icon: "swal2-noanimation"},
        hideClass: {popup: '',},
        background: 'none',
        backdrop: `rgba(250, 250, 250, 0.65)`,
        grow: 'fullscreen'
    });
}