import { FileTextOutlined, AppstoreOutlined, FolderOpenOutlined, DeleteOutlined, BarChartOutlined, SettingOutlined, BellOutlined, } from '@ant-design/icons';
// permission: ["inbox"],
export const menuList: any[] = [
  {
    key: '/applications/home',
    icon: <AppstoreOutlined />,
    label: 'Home',
    excludeRoles: ['Maker', 'Admin', 'Checker', 'Auditor', 'BUHead'],
    onClick: () => {
      sessionStorage.clear();
    }
  },
  {
    key: '/applications/exam',
    icon: <FileTextOutlined />,
    label: 'Exam',
    excludeRoles: ['Maker', 'Admin', 'Checker', 'Auditor', 'BUHead'],
  },
  {
    key: '/applications/dashboard',
    icon: <AppstoreOutlined />,
    label: 'แดชบอร์ด',
    permission: 'all',
    onClick: () => {
      sessionStorage.clear();
    }
  },
  {
    key: '/applications/classification',
    icon: <FolderOpenOutlined />,
    label: 'การจำแนกข้อมูล',
    roles: ['Admin', 'Checker', 'BUHead', 'Maker'],
    excludeRoles: ['Auditor'],
    onClick: () => {
      sessionStorage.clear();
    }
  },
  {
    key: '/applications/destruction',
    icon: <DeleteOutlined />,
    label: 'การทำลายข้อมูล',
    roles: ['Admin', 'Checker', 'BUHead', 'Maker'],
    excludeRoles: ['Auditor'],
    onClick: () => {
      sessionStorage.clear();
    }
  },
  {
    key: '/applications/log',
    icon: <FileTextOutlined />,
    label: 'บันทึกการใช้งาน',
    permission: 'auditLog',
    onClick: () => {
      sessionStorage.clear();
    }
  },
  {
    key: '/applications/report',
    icon: <BarChartOutlined />,
    label: 'รายงาน',
    roles: ['Admin', 'Auditor'],
    excludeRoles: ['Maker']
  },
  {
    key: '/applications/',
    icon: <SettingOutlined />,
    label: 'ตั้งค่าระบบ',
    permission: 'all',
    onClick: () => {
      // sessionStorage.clear();
    }
  },
];
