"use client";

import React, { useState } from 'react';
import { Tabs } from 'antd';
import ClassificationReport from '@/components/shared-components/report/classificationReport';
import DestructionReport from '@/components/shared-components/report/destructionReport';
import OverdueDestruction from '@/components/shared-components/report/overdueDestruction';
import MissingEvidence from '@/components/shared-components/report/missingEvidence';

export default function ReportMain() {
  const [activeTab, setActiveTab] = useState('1');

  const items = [
    { key: '1', label: 'Classification Report' },
    { key: '2', label: 'Destruction Report' },
  { key: '3', label: 'Overdue Destruction' },
    { key: '4', label: 'Missing Evidence' },
  ];

  const renderContent = () => {
    switch (activeTab) {
      case '1':
        return <ClassificationReport />;
      case '2':
        return <DestructionReport />;
      case '3':
        return <OverdueDestruction />;
      case '4':
        return <MissingEvidence />;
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

        {renderContent()}
      </div>
    </div>
  );
}