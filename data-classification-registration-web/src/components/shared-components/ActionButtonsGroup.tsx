import React, { useMemo } from 'react';
import { Button, Space } from 'antd';
import { getOidc } from '@/services/getOidc.service';
import { viewDetailButtons, ActionButtonConfig } from './buttonConfig';
import { usePermission } from '@/config/PermissionContext'; 

interface ActionButtonsGroupProps {
  status: string;
  onActionClick: (key: string) => void;
}

export default function ActionButtonsGroup({ status, onActionClick }: ActionButtonsGroupProps) {
  
  const { role, can } = usePermission();

  const hasAccess = (btn: ActionButtonConfig) => {
  const activeRole = role || '';

  if (btn.excludeRoles && btn.excludeRoles.includes(activeRole)) {
    return false;
  }

  if (btn.roles && Array.isArray(btn.roles) && btn.roles.length > 0) {
    if (!btn.roles.includes(activeRole)) {
      return false;
    }

    }

  if (btn.permission && btn.permission !== 'all') {
    return can(btn.permission as any);
  }return true;
};

  const visibleButtons = useMemo(() => {
    return viewDetailButtons.filter(btn => {
      const isStatusPass = btn.shouldShowByStatus(status);
      const isRolePass = hasAccess(btn);
      return isStatusPass && isRolePass;
    });
  }, [status, role, can]);

  return (
    <Space size="middle">
      {visibleButtons.map((btn: ActionButtonConfig) => {
        const dynamicValues = btn.dynamicProps ? btn.dynamicProps(status) : {};
        const displayLabel = dynamicValues.label || btn.label;
        const mergedStyle = { ...btn.style, ...dynamicValues.style };

        return (
          <Button
            key={btn.key}
            icon={btn.icon}
            danger={btn.danger}
            style={mergedStyle}
            onClick={() => onActionClick(btn.key)}
          >
            {displayLabel}
          </Button>
        );
      })}
    </Space>
  );
}