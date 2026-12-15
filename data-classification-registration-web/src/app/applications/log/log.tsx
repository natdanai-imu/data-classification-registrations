"use client";

import React, { useState } from 'react';
import { Tabs } from 'antd';
import ActivityLog from '@/components/shared-components/Log/activitylog';
import AuditLogComponent from '@/components/shared-components/Log/auditlog';

export default function LogMain() {
  const [activeTab, setActiveTab] = useState('1');

  const items = [
    { key: '1', label: 'Activity Log' },
    { key: '2', label: 'Audit Log' },
  ];

  const renderContent = () => {
    switch (activeTab) {
      case '1':
        return <ActivityLog />;
      case '2':
        return <AuditLogComponent />;
      default:
        return null;
    }
  };

  const currentTab = items.find((i) => i.key === activeTab);

  return (
    <div style={{ backgroundColor: '#f0f2f5', minHeight: '100vh', padding: '0 0 24px 0' }}>
      <div style={{ backgroundColor: '#ffffff', borderBottom: '1px solid #e8e8e8' }}>
        <Tabs 
          activeKey={activeTab} 
          onChange={(key) => setActiveTab(key)}
          items={items}
          tabBarStyle={{ marginBottom: 0, paddingLeft: 24 }}
        />
      </div>

      <div style={{ padding: '24px' }}>
        <h2 style={{ color: '#003a8c', marginBottom: 4, fontSize: '24px', fontWeight: 'bold' }}>
          {activeTab === '1' ? 'บันทึกการใช้งาน' : 'ประวัติการใช้งาน'}
        </h2>
        <p style={{ color: '#8c8c8c', marginBottom: 24 }}>
          {activeTab === '1' ? 'Activity Log' : 'Audit Log'}
        </p>

        {renderContent()}
      </div>
    </div>
  );
}