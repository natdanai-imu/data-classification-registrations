"use client";

import React, { useState, useEffect } from 'react';
import { Table, Input, Button, Pagination } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { SearchOutlined, LeftOutlined, RightOutlined, DoubleLeftOutlined, DoubleRightOutlined } from '@ant-design/icons';

// --- Data Structure for Table Row ---
interface DataType {
  key: string;
  department: string;     // หน่วยงาน (จาก bu)
  assetId: string;        // รหัสสินทรัพย์
  documentName: string;   // ชื่อเอกสาร
  dueMonth: string;       // เดือนที่ครบกำหนด
  dueDate: string;        // วันที่ครบกำหนด (แปลง Format แล้ว)
  status: string;         // สถานะ
  overdueDays: string;    // จำนวนวันที่เกินกำหนด (จาก daysOverdue)
  createdBy: string;      // ผู้จัดทำ (จาก maker)
  remark: string;         // หมายเหตุ
}

export default function OverdueDestruction() {
  const [searchText, setSearchText] = useState('');
  const [data, setData] = useState<DataType[]>([]);
  const [loading, setLoading] = useState(false);
  
  // States สำหรับ Pagination
  const [currentPage, setCurrentPage] = useState(1);
  const pageSize = 12;


  useEffect(() => {
    const fetchData = async () => {
      setLoading(true);
      try {
        const response = await fetch('/api/Report/overdue-destruction');
        const result = await response.json();

        if (result.success === true && result.data && result.data.status === "Success") {
          
          const targetData = result.data.data;

          const formattedData: DataType[] = targetData.map((item: any, index: number) => {
            
            const dateObj = new Date(item.dueDate);
            const day = dateObj.getDate().toString().padStart(2, '0');
            const month = (dateObj.getMonth() + 1).toString().padStart(2, '0');
            const year = dateObj.getFullYear();
            const formattedDate = `${day}/${month}/${year}`;

            return {
              key: index.toString(),
              department: item.bu,
              assetId: item.assetId,
              documentName: item.documentName,
              dueMonth: item.dueMonth,
              dueDate: formattedDate,
              status: item.status,
              overdueDays: item.daysOverdue?.toString() || "-",
              createdBy: item.maker,
              remark: item.remark,
            };
          });

          setData(formattedData);
        }
      } catch (error) {
        console.error("Error fetching data:", error);
      } finally {
        setLoading(false);
      }
    };

    fetchData();
  }, []);

  const filteredData = data.filter((item) => {
    const searchLower = searchText.toLowerCase();
    return (
      item.department.toLowerCase().includes(searchLower) ||
      item.assetId.toLowerCase().includes(searchLower) ||
      item.documentName.toLowerCase().includes(searchLower) ||
      item.createdBy.toLowerCase().includes(searchLower) ||
      item.status.toLowerCase().includes(searchLower)
    );
  });

  const currentTableData = filteredData.slice((currentPage - 1) * pageSize, currentPage * pageSize);

  const columns: ColumnsType<DataType> = [
    { title: 'หน่วยงาน', dataIndex: 'department', key: 'department', align: 'center' },
    { title: 'รหัสสินทรัพย์', dataIndex: 'assetId', key: 'assetId', align: 'center' },
    { title: 'ชื่อเอกสาร', dataIndex: 'documentName', key: 'documentName', align: 'center' },
    { title: 'เดือนที่ครบกำหนด', dataIndex: 'dueMonth', key: 'dueMonth', align: 'center' },
    { title: 'วันที่ครบกำหนด', dataIndex: 'dueDate', key: 'dueDate', align: 'center' },
    { title: 'สถานะ', dataIndex: 'status', key: 'status', align: 'center' },
    { title: 'จำนวนวันที่เกินกำหนด', dataIndex: 'overdueDays', key: 'overdueDays', align: 'center' },
    { title: 'ผู้จัดทำ', dataIndex: 'createdBy', key: 'createdBy', align: 'center' },
    { title: 'หมายเหตุ', dataIndex: 'remark', key: 'remark', align: 'center' },
  ];

  return (
    <div style={{ padding: '24px', backgroundColor: '#f0f2f5', minHeight: '100vh' }}>
      <div style={{ marginBottom: '24px' }}>
        <h1 style={{ fontSize: '28px', fontWeight: 'bold', color: '#003a8c', margin: '0 0 4px 0' }}>
          รายการทำลายที่เกินกำหนด
        </h1>
        <p style={{ color: '#8c8c8c', margin: 0, fontSize: '16px' }}>Overdue Destruction</p>
      </div>

      <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8' }}>
        
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '12px', marginBottom: '20px' }}>
          <Input
            placeholder="ค้นหา หน่วยงาน, รหัสสินทรัพย์, ชื่อเอกสาร..."
            value={searchText}
            onChange={(e) => {
              setSearchText(e.target.value);
              setCurrentPage(1);
            }}
            style={{ width: 280, borderRadius: '8px' }}
          />
          <Button
            type="primary"
            icon={<SearchOutlined />}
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
          dataSource={currentTableData} 
          loading={loading} 
          bordered
          pagination={false}
          rowKey="key"
          style={{ marginBottom: '16px' }}
        />

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', color: '#8c8c8c', fontSize: '14px' }}>
          <span>แสดงจำนวนแถว: {currentTableData.length}</span>
          <Pagination
            current={currentPage}
            total={filteredData.length}
            pageSize={pageSize}
            onChange={(page) => setCurrentPage(page)}
            showSizeChanger={false}
            itemRender={(page, type, originalElement) => {
              if (type === 'prev') return <Button icon={<LeftOutlined />} type="text" />;
              if (type === 'next') return <Button icon={<RightOutlined />} type="text" />;
              if (type === 'jump-prev') return <Button icon={<DoubleLeftOutlined />} type="text" />;
              if (type === 'jump-next') return <Button icon={<DoubleRightOutlined />} type="text" />;
              return originalElement;
            }}
          />
        </div>

      </div>
      <div style={{ display: 'flex', justifyContent: 'end', alignItems: 'center', color: '#8c8c8c', fontSize: '14px' , marginTop:'24px'}}>
        <span> ผลลัพธ์ทั้งหมด {filteredData.length} รายการ</span>
      </div>
    </div>
  );
}