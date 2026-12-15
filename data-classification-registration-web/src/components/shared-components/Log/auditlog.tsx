"use client";

import React, { useState, useEffect } from 'react';
import { Table, Input, Button, Pagination, message } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { SearchOutlined, LeftOutlined, RightOutlined, DoubleLeftOutlined, DoubleRightOutlined } from '@ant-design/icons';

// Interface ตรงตาม Schema ใน Database
interface AuditLogApiType {
  _id: {
    $oid: string;
  };
  timestamp: {
    $date: string;
  };
  userSystem: string;
  actionPerformed: string;
  resourceAsset: string;
  result: string;
  severity: string;
  ipLocation: string;
  notes: string;
}

export default function AuditLogComponent() {
  const [searchText, setSearchText] = useState('');
  const [loading, setLoading] = useState<boolean>(false);
  const [data, setData] = useState<AuditLogApiType[]>([]);
  const [filteredData, setFilteredData] = useState<AuditLogApiType[]>([]);

  // State สำหรับ Pagination
  const [currentPage, setCurrentPage] = useState<number>(1);
  const pageSize = 12;

  // ฟังก์ชันดึงค่าจาก Mongo Object (_id หรือ timestamp)
  const getMongoValue = (field: any): string => {
    if (!field) return '-';
    if (typeof field === 'string') return field;
    if (typeof field === 'object') {
      if (field.$oid) return field.$oid;
      if (field.$date) return field.$date;
    }
    return '-';
  };

  // ฟังก์ชันแปลง ISO Date string ("2026-08-03T02:46:34.854Z") เป็น "03/08/2026 09.46" (เวลาท้องถิ่น)
  const formatDate = (rawDate: any) => {
    const dateStr = getMongoValue(rawDate);
    if (!dateStr || dateStr === '-') return '-';
    try {
      const date = new Date(dateStr);
      if (isNaN(date.getTime())) return '-';

      const day = String(date.getDate()).padStart(2, '0');
      const month = String(date.getMonth() + 1).padStart(2, '0');
      const year = date.getFullYear();
      const hours = String(date.getHours()).padStart(2, '0');
      const minutes = String(date.getMinutes()).padStart(2, '0');

      return `${day}/${month}/${year} ${hours}.${minutes}`;
    } catch {
      return dateStr;
    }
  };

  // ดึงข้อมูลจาก API /api/AuditLog/auditlog
  const fetchAuditLogs = async () => {
    setLoading(true);
    try {
      const response = await fetch('/api/AuditLog/auditlog');
      if (!response.ok) {
        throw new Error('Network response was not ok');
      }
      const result = await response.json();
      const logData = Array.isArray(result) ? result : result.data || [];
      setData(logData);
      setFilteredData(logData);
    } catch (error) {
      console.error("Error fetching audit logs:", error);
      message.error("ไม่สามารถดึงข้อมูลบันทึกประวัติการใช้งานได้");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchAuditLogs();
  }, []);

  // ฟังก์ชัน ค้นหาข้อมูล
  const handleSearch = () => {
    setCurrentPage(1); // รีเซ็ตไปหน้าแรกเมื่อค้นหา
    if (!searchText) {
      setFilteredData(data);
      return;
    }
    const lowerSearch = searchText.toLowerCase();
    const filtered = data.filter((item) => {
      const userSys = item.userSystem || '';
      const action = item.actionPerformed || '';
      const resource = item.resourceAsset || '';
      const resVal = item.result || '';
      const sev = item.severity || '';
      const ipLoc = item.ipLocation || '';
      const noteVal = item.notes || '';

      return (
        userSys.toLowerCase().includes(lowerSearch) ||
        action.toLowerCase().includes(lowerSearch) ||
        resource.toLowerCase().includes(lowerSearch) ||
        resVal.toLowerCase().includes(lowerSearch) ||
        sev.toLowerCase().includes(lowerSearch) ||
        ipLoc.toLowerCase().includes(lowerSearch) ||
        noteVal.toLowerCase().includes(lowerSearch)
      );
    });
    setFilteredData(filtered);
  };

  const columns: ColumnsType<AuditLogApiType> = [
    {
      title: 'เวลาที่บันทึก',
      dataIndex: 'timestamp',
      key: 'timestamp',
      align: 'center',
      render: (ts) => formatDate(ts),
    },
    {
      title: 'ผู้ใช้งาน/ระบบ',
      dataIndex: 'userSystem',
      key: 'userSystem',
      align: 'center',
      render: (val) => val || '-',
    },
    {
      title: 'การกระทำ',
      dataIndex: 'actionPerformed',
      key: 'actionPerformed',
      align: 'center',
      render: (val) => val || '-',
    },
    {
      title: 'ทรัพยากร/สินทรัพย์',
      dataIndex: 'resourceAsset',
      key: 'resourceAsset',
      align: 'center',
      render: (val) => val || '-',
    },
    {
      title: 'ผลลัพธ์',
      dataIndex: 'result',
      key: 'result',
      align: 'center',
      render: (val) => val || '-',
    },
    {
      title: 'ระดับความรุนแรง',
      dataIndex: 'severity',
      key: 'severity',
      align: 'center',
      render: (val) => val || '-',
    },
    {
      title: 'ไอพี/ตำแหน่งที่ตั้ง',
      dataIndex: 'ipLocation',
      key: 'ipLocation',
      align: 'center',
      render: (val) => val || '-',
    },
    {
      title: 'บันทึกเพิ่มเติม',
      dataIndex: 'notes',
      key: 'notes',
      align: 'center',
      render: (val) => val || '-',
    },
  ];

  // ตัดข้อมูลแสดงผลตามหน้าปัจจุบัน (pageSize = 12)
  const paginatedData = filteredData.slice(
    (currentPage - 1) * pageSize,
    currentPage * pageSize
  );

  return (
    <div style={{ padding: '24px', backgroundColor: '#f0f2f5', minHeight: '100vh' }}>
      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '12px', marginBottom: '20px' }}>
        <Input
          placeholder="กรุณาระบุ"
          value={searchText}
          onChange={(e) => setSearchText(e.target.value)}
          onPressEnter={handleSearch}
          allowClear
          style={{ width: 280, borderRadius: '8px' }}
        />
        <Button
          type="primary"
          icon={<SearchOutlined />}
          onClick={handleSearch}
          style={{
            backgroundColor: '#003a8c',
            borderColor: '#003a8c',
            borderRadius: '8px',
            paddingLeft: '24px',
            paddingRight: '24px',
          }}
        >
          ค้นหา
        </Button>
      </div>

      <Table
        columns={columns}
        dataSource={paginatedData}
        loading={loading}
        bordered
        pagination={false}
        rowKey={(record) => {
          const id = getMongoValue(record._id);
          if (id && id !== '-') return id;

          const ts = getMongoValue(record.timestamp);
          const user = record.userSystem || 'user';
          const action = record.actionPerformed || 'action';

          return `${user}-${ts}-${action}-${Math.random()}`;
        }}
        style={{ marginBottom: '16px' }}
      />

      <div style={{ marginTop: '-16px' }}>
        <div
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            backgroundColor: '#fafafa',
            padding: '12px 16px',
            border: '1px solid #f0f0f0',
            borderTop: 'none',
            fontSize: '14px',
            color: '#262626'
          }}
        >
          <span>แสดงจำนวนแถว: {paginatedData.length}</span>

          <Pagination
            current={currentPage}
            pageSize={pageSize}
            total={filteredData.length}
            onChange={(page) => setCurrentPage(page)}
            showSizeChanger={false}
            itemRender={(page, type, originalElement) => {
              if (type === 'prev') return <Button icon={<LeftOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
              if (type === 'next') return <Button icon={<RightOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
              if (type === 'jump-prev') return <Button icon={<DoubleLeftOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
              if (type === 'jump-next') return <Button icon={<DoubleRightOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
              return originalElement;
            }}
          />
        </div>

        <div
          style={{
            display: 'flex',
            justifyContent: 'flex-end',
            marginTop: '12px',
            fontSize: '14px',
            color: '#8c8c8c'
          }}
        >
          <span>ผลลัพธ์ทั้งหมด {filteredData.length} รายการ</span>
        </div>
      </div>
    </div>
  );
}