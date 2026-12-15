"use client";

import React, { useState, useEffect } from 'react';
import { Table, Input, Button, Pagination, Spin, message } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { SearchOutlined, LeftOutlined, RightOutlined, DoubleLeftOutlined, DoubleRightOutlined } from '@ant-design/icons';
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  Legend
} from 'recharts';

interface TableDataType {
  key: string;
  date: string;
  l1: string;
  l2: string;
  l3: string;
  l4: string;
  progress: number;
  yes: string | number;
  no: string | number;
  na: string | number;
  note: string;
}

interface DeletionChartData {
  department: string;
  Total: number;
}

interface RatioChartData {
  department: string;
  yes: number;
  no: number;
  na: number;
}

export default function DestructionReport() {
  const [searchText, setSearchText] = useState('');
  const [loading, setLoading] = useState<boolean>(false);

  const [rawData, setRawData] = useState<TableDataType[]>([]);
  const [filteredData, setFilteredData] = useState<TableDataType[]>([]);
  const [chart1Data, setChart1Data] = useState<DeletionChartData[]>([]);
  const [chart2Data, setChart2Data] = useState<RatioChartData[]>([]);

  const [currentPage, setCurrentPage] = useState(1);
  const pageSize = 12;

  useEffect(() => {
    const fetchReportData = async () => {
      setLoading(true);
      try {
        const response = await fetch('/api/Report/destruction-progress');
        if (!response.ok) throw new Error('ไม่สามารถดึงข้อมูลรายงานได้');

        const json = await response.json();
        
        // 🛠️ แก้ไขตรงนี้: ครอบอีกรอบ ถ้ามีโครงสร้าง data ซ้อน data ให้ดึงตัวในมาใช้
        const payload = (json.data && json.data.status === "Success") ? json.data : json;
        
        if (payload.status === "Success" && payload.data) {
          const { tableRows, graph1Data, graph2Data } = payload.data;

          const mappedTableData: TableDataType[] = (tableRows || []).map((row: any, index: number) => ({
            key: String(index),
            date: row.date || '-',
            l1: row.l1 || '-',
            l2: row.l2 || '-',
            l3: row.l3 || '-',
            l4: row.l4 || '-',
            progress: row.percentComplete * 100, 
            yes: row.yesCount === 0 ? '-' : row.yesCount,
            no: row.noCount === 0 ? '-' : row.noCount,
            na: row.naCount === 0 ? '-' : row.naCount,
            note: row.remark || '-',
          }));
          setRawData(mappedTableData);
          setFilteredData(mappedTableData);

          const mappedGraph1: DeletionChartData[] = (graph1Data || []).map((row: any) => ({
            department: row.department,
            Total: Number((row.percentComplete * 100).toFixed(2)) 
          }));
          setChart1Data(mappedGraph1);

          const mappedGraph2: RatioChartData[] = (graph2Data || []).map((row: any) => {
            const total = row.sumOfYes + row.sumOfNo + row.sumOfNa;
            return {
              department: row.department,
              yes: total > 0 ? Number(((row.sumOfYes / total) * 100).toFixed(2)) : 0,
              no: total > 0 ? Number(((row.sumOfNo / total) * 100).toFixed(2)) : 0,
              na: total > 0 ? Number(((row.sumOfNa / total) * 100).toFixed(2)) : 0,
            };
          });
          setChart2Data(mappedGraph2);
        }
      } catch (error) {
        console.error('Fetch Report Error:', error);
        message.error('เกิดข้อผิดพลาดในการดึงข้อมูลรายงาน');
      } finally {
        setLoading(false);
      }
    };

    fetchReportData();
  }, []);

  useEffect(() => {
    if (!searchText.trim()) {
      setFilteredData(rawData);
    } else {
      const lowerSearch = searchText.toLowerCase();
      const filtered = rawData.filter(item => 
        String(item.l1).toLowerCase().includes(lowerSearch) ||
        String(item.l2).toLowerCase().includes(lowerSearch) ||
        String(item.l3).toLowerCase().includes(lowerSearch) ||
        String(item.l4).toLowerCase().includes(lowerSearch) ||
        String(item.note).toLowerCase().includes(lowerSearch) ||
        String(item.date).toLowerCase().includes(lowerSearch)
      );
      setFilteredData(filtered);
    }
    setCurrentPage(1); // รีเซ็ตหน้ากลับไปหน้าแรกเสมอเวลาค้นหา
  }, [searchText, rawData]);

  // หั่นข้อมูลตามหน้าเพื่อเอาไปใส่ในตาราง
  const paginatedData = filteredData.slice((currentPage - 1) * pageSize, currentPage * pageSize);

  // Table Columns
  const columns: ColumnsType<TableDataType> = [
    { title: 'วันที่', dataIndex: 'date', key: 'date', align: 'center' },
    { title: 'L1', dataIndex: 'l1', key: 'l1', align: 'center' },
    { title: 'L2', dataIndex: 'l2', key: 'l2', align: 'center' },
    { title: 'L3', dataIndex: 'l3', key: 'l3', align: 'center' },
    { title: 'L4', dataIndex: 'l4', key: 'l4', align: 'center' },
    { 
      title: '% ความคืบหน้า', 
      dataIndex: 'progress', 
      key: 'progress', 
      align: 'center',
      render: (val: number) => `${Number(val).toFixed(0)}%` 
    },
    { title: 'ใช่', dataIndex: 'yes', key: 'yes', align: 'center' },
    { title: 'ไม่ใช่', dataIndex: 'no', key: 'no', align: 'center' },
    { title: 'ไม่เกี่ยวข้อง', dataIndex: 'na', key: 'na', align: 'center' },
    { title: 'หมายเหตุ', dataIndex: 'note', key: 'note', align: 'left' },
  ];

  return (
    <div style={{ padding: '24px', backgroundColor: '#f0f2f5', minHeight: '100vh' }}>
      
      {/* Title Section */}
      <div style={{ marginBottom: '24px' }}>
        <h1 style={{ fontSize: '28px', fontWeight: 'bold', color: '#003a8c', margin: '0 0 4px 0' }}>
          รายงานการทำลาย
        </h1>
        <p style={{ color: '#8c8c8c', margin: 0, fontSize: '16px' }}>Destruction Report</p>
      </div>

      <Spin spinning={loading} description="กำลังโหลดข้อมูลรายงาน...">
        <div style={{ display: 'flex', flexDirection: 'column', gap: '24px' }}>

          {/* ================= 1. TABLE SECTION ================= */}
          <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8' }}>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '12px', marginBottom: '20px' }}>
              <Input
                placeholder="ค้นหา (วันที่, L1-L4, หมายเหตุ)"
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
                style={{ width: 280, borderRadius: '8px' }}
                allowClear
              />
              <Button
                type="primary"
                icon={<SearchOutlined />}
                style={{ backgroundColor: '#003a8c', borderColor: '#003a8c', borderRadius: '8px', paddingLeft: '24px', paddingRight: '24px' }}
              >
                ค้นหา
              </Button>
            </div>

            <Table
              columns={columns}
              dataSource={paginatedData}
              bordered
              pagination={false} // ปิด pagination เดิมของ antd แล้วใช้ด้านล่างแทน
              rowKey="key"
              style={{ marginBottom: '16px' }}
              locale={{ emptyText: "ไม่พบข้อมูล" }}
            />

            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', color: '#8c8c8c', fontSize: '14px' }}>
              <span>แสดงจำนวนแถว: {paginatedData.length}</span>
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
              <span>ผลลัพธ์ทั้งหมด {filteredData.length} รายการ</span>
            </div>
          </div>

          {/* ================= 2. VERTICAL BAR CHART (Total % Complete of Data Deletion) ================= */}
          <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8' }}>
            <h3 style={{ textAlign: 'center', fontSize: '18px', fontWeight: 'bold', color: '#333', marginBottom: '24px' }}>
              Total % Complete of Data Deletion
            </h3>
            <div style={{ width: '100%', height: 400 }}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chart1Data} margin={{ top: 20, right: 30, left: 10, bottom: 90 }}>
                  <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#f0f0f0" />
                  <XAxis dataKey="department" interval={0} angle={-35} textAnchor="end" tick={{ fontSize: 11, fill: '#333' }} />
                  <YAxis domain={[0, 100]} ticks={[0, 20, 40, 60, 80, 100]} tickFormatter={(v) => `${v}%`} axisLine={false} tickLine={false} />
                  <Tooltip formatter={(value) => `${value}%`} />
                  <Legend verticalAlign="bottom" align="center" wrapperStyle={{ paddingTop: '20px' }} />
                  <Bar dataKey="Total" fill="#30b0ff" radius={[4, 4, 0, 0]} barSize={28} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>

          {/* ================= 3. HORIZONTAL STACKED BAR CHART (Ratio of yes, No, N/A) ================= */}
          <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8' }}>
            <h3 style={{ textAlign: 'center', fontSize: '18px', fontWeight: 'bold', color: '#333', marginBottom: '24px' }}>
              Ratio of Yes, No, N/A
            </h3>
            <div style={{ width: '100%', height: 550 }}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart layout="vertical" data={chart2Data} margin={{ top: 20, right: 30, left: 200, bottom: 20 }}>
                  <CartesianGrid strokeDasharray="3 3" horizontal={false} stroke="#f0f0f0" />
                  <XAxis type="number" domain={[0, 100]} tickFormatter={(v) => `${v}%`} tick={{ fontSize: 12, fill: '#666' }} />
                  <YAxis type="category" dataKey="department" tick={{ fontSize: 11, fill: '#333' }} width={200} />
                  <Tooltip formatter={(value) => `${value}%`} />
                  <Legend verticalAlign="middle" align="right" layout="vertical" />
                  <Bar dataKey="yes" name="Sum of Yes" stackId="a" fill="#4472c4" barSize={18} />
                  <Bar dataKey="no" name="Sum of No" stackId="a" fill="#ed7d31" />
                  <Bar dataKey="na" name="Sum of N/A" stackId="a" fill="#a5a5a5" />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>

          {/* ================= 4. VERTICAL STACKED BAR CHART (Ratio of yes, No, N/A) ================= */}
          <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8' }}>
            <h3 style={{ textAlign: 'center', fontSize: '18px', fontWeight: 'bold', color: '#333', marginBottom: '24px' }}>
              Ratio of Yes, No, N/A
            </h3>
            <div style={{ width: '100%', height: 450 }}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chart2Data} margin={{ top: 20, right: 30, left: 10, bottom: 90 }}>
                  <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#f0f0f0" />
                  <XAxis dataKey="department" interval={0} angle={-35} textAnchor="end" tick={{ fontSize: 11, fill: '#333' }} />
                  <YAxis domain={[0, 100]} tickFormatter={(v) => `${v}%`} tick={{ fontSize: 12, fill: '#666' }} axisLine={false} tickLine={false} />
                  <Tooltip formatter={(value) => `${value}%`} />
                  <Legend verticalAlign="middle" align="right" layout="vertical" />
                  <Bar dataKey="yes" name="Sum of Yes" stackId="a" fill="#4472c4" barSize={28} />
                  <Bar dataKey="no" name="Sum of No" stackId="a" fill="#ed7d31" />
                  <Bar dataKey="na" name="Sum of N/A" stackId="a" fill="#a5a5a5" />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>

        </div>
      </Spin>
    </div>
  );
}