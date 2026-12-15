'use client';
import { Divider, Menu, Modal } from 'antd';
import { useForm } from 'antd/es/form/Form';
import { usePathname, useRouter } from 'next/navigation';
import React, { useEffect, useState } from 'react';
import { useDispatch } from 'react-redux';
import { menuList } from '@/constants/menu';
import { setApplicationMode } from '@/redux/features/applicationModeSlice';
import { closeLoadding, openLoadding } from '@/utils/pageLoadding';
import { usePermission } from '@/config/PermissionContext'; // 👈 นำเข้า usePermission

const MenuComponent = ({ onNavigate }: any) => {
  const router = useRouter();
  const pathname = usePathname();
  const [form] = useForm();
  const [openModal, setopenModal] = useState(false);
  const [typeApplication, settypeApplication] = useState('');
  const [menuPermission, setMenuPermission] = useState<any>([]);

  const dispatch = useDispatch();
  const { role, can } = usePermission(); // 👈 1. ดึง role และ can มาใช้

  const onCloseModal = () => {
    setopenModal(false);
  };

  const hasAccess = (item: any) => {
    if (item.excludeRoles && item.excludeRoles.includes(role)) {
      return false;
    }

    if (!item.permission || item.permission === 'all') {
      return true;
    }

    return can(item.permission);
  };
  useEffect(() => {
    if (menuList && Array.isArray(menuList)) {
      const filtered = menuList.filter((item) => hasAccess(item));
      const cleanMenu = filtered.map(({ excludeRoles, permission, ...rest }) => rest);

      setMenuPermission(cleanMenu);
    }
  }, [role]);

  const onClickNavigate = (item: any) => {
    if (item.key !== pathname) {
      if (item.key === '/location/new') {
        settypeApplication('Location');
        setopenModal(true);
      } else {
        router.push(item.key, { scroll: false });
        if (onNavigate) {
          onNavigate();
        }
      }
    }
  };

  const onCreateApp = () => {
    openLoadding('Createing Application...');
    // whencall api create rule id
    setopenModal(false);
    setTimeout(() => {
      closeLoadding();
      dispatch(setApplicationMode({ mode: 'EDIT', isLock: false }));
      router.push('/edc/application-report', { scroll: false });
      // dispatch() //data
    }, 2000);
  };

  return (
    <>
      <Menu
        theme="light"
        mode="inline"
        selectedKeys={[pathname]}
        onClick={(e) => {
          onClickNavigate(e);
        }}
        items={menuPermission}
      />
      {/* {isOpenMenu && (
        <Menu
          theme="light"
          mode="inline"
          selectedKeys={[pathname]}
          onClick={(e) => {
            onClickNavigate(e);
          }}
          items={menuList}
          openKeys={["/sme-loan/individual"]}
        />
      )}
      {!isOpenMenu && (
        <Menu
          theme="light"
          mode="inline"
          selectedKeys={[pathname]}
          onClick={(e) => {
            onClickNavigate(e);
          }}
          items={menuList}
        />
      )} */}
      <Modal
        open={openModal}
        title="Confirm Create Application"
        style={{ top: 30 }}
        width={500}
        onOk={onCreateApp}
        okText="Create Application"
        cancelText="Cancel"
        onCancel={onCloseModal}
      >
        <Divider style={{ marginTop: 0, marginBottom: 5 }} />
        <p className="text-[15px] m-5">
          ต้องการสร้าง
          <span style={{ color: '#033ca6' }}>{typeApplication}</span> หรือไม่ ?
        </p>
      </Modal>
    </>
  );
};

export default MenuComponent;
