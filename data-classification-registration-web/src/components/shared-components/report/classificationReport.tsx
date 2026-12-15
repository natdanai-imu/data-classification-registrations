"use client";

import React, { useState, useEffect } from 'react';
import { Table, Input, Button, Pagination } from 'antd';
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

interface ChartData {
    department: string;
    percentComplete: number;
}

interface DataType {
    key: string;
    date: string;
    l1: string;
    l2: string;
    l3: string;
    l4: string;
    percentComplete: number;
    totalCount: number;
    approvedCount: number;
}

export default function ClassificationReport() {
    const [searchText, setSearchText] = useState('');
    const [tableData, setTableData] = useState<DataType[]>([]);
    const [chartData, setChartData] = useState<ChartData[]>([]);
    const [loading, setLoading] = useState<boolean>(true);
    
    const [currentPage, setCurrentPage] = useState(1);
    const pageSize = 12;

    useEffect(() => {
        const fetchData = async () => {
            try {
                setLoading(true);
                const response = await fetch('/api/Report/classification-progress');
                const result = await response.json();

                if (result.success === true && result.data && result.data.status === "Success") {
                    
                    const innerData = result.data.data;

                    if (innerData.tableRows) {
                        const formattedTableData = innerData.tableRows.map((row: any, index: number) => ({
                            ...row,
                            key: index.toString(),
                        }));
                        setTableData(formattedTableData);
                    }
                    
                    if (innerData.graphData) {
                        setChartData(innerData.graphData);
                    }
                }
            } catch (error) {
                console.error("Error fetching data:", error);
            } finally {
                setLoading(false);
            }
        };

        fetchData();
    }, []);

    const filteredData = tableData.filter((item) => {
        const searchLower = searchText.toLowerCase();
        return (
            item.l1.toLowerCase().includes(searchLower) ||
            item.l2.toLowerCase().includes(searchLower) ||
            item.l3.toLowerCase().includes(searchLower) ||
            item.l4.toLowerCase().includes(searchLower) ||
            item.date.includes(searchLower)
        );
    });

    const currentTableData = filteredData.slice((currentPage - 1) * pageSize, currentPage * pageSize);

    const columns: ColumnsType<DataType> = [
        { title: 'วันที่', dataIndex: 'date', key: 'date', align: 'center' },
        { title: 'L1', dataIndex: 'l1', key: 'l1', align: 'center' },
        { title: 'L2', dataIndex: 'l2', key: 'l2', align: 'center' },
        { title: 'L3', dataIndex: 'l3', key: 'l3', align: 'center' },
        { title: 'L4', dataIndex: 'l4', key: 'l4', align: 'center' },
        { 
            title: '% ความคืบหน้า', 
            dataIndex: 'percentComplete', 
            key: 'percentComplete', 
            align: 'center',
            render: (value) => `${value}%`
        },
    ];

    return (
        <div style={{ padding: '24px', backgroundColor: '#f0f2f5', minHeight: '100vh' }}>
            <div style={{ marginBottom: '24px' }}>
                <h1 style={{ fontSize: '28px', fontWeight: 'bold', color: '#1d39c4', margin: '0 0 4px 0' }}>
                    รายงานการจัดชั้นข้อมูล
                </h1>
                <p style={{ color: '#8c8c8c', margin: 0, fontSize: '16px' }}>Classification Report</p>
            </div>

            <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8' }}>
                
                <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '12px', marginBottom: '20px' }}>
                    <Input
                        placeholder="ค้นหา L1, L2, L3, L4..."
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
                        style={{ backgroundColor: '#003a8c', borderColor: '#003a8c', borderRadius: '8px', paddingLeft: '24px', paddingRight: '24px' }}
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
                    <span>ผลลัพธ์ทั้งหมด {filteredData.length} รายการ</span>
                </div>

                <div style={{ backgroundColor: '#ffffff', borderRadius: '16px', padding: '24px', border: '1px solid #e8e8e8', marginTop: '24px' }}>
                    <div style={{ marginBottom: '40px', padding: '16px 0' }}>
                        <h3 style={{ textAlign: 'center', fontSize: '18px', fontWeight: 'bold', color: '#333', marginBottom: '24px' }}>
                            Total % Complete of Data Class
                        </h3>
                        <div style={{ width: '100%', height: 420 }}>
                            <ResponsiveContainer width="100%" height="100%">
                                <BarChart
                                    data={chartData}
                                    margin={{ top: 20, right: 30, left: 10, bottom: 90 }}
                                >
                                    <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#f0f0f0" />
                                    <XAxis
                                        dataKey="department"
                                        interval={0}
                                        angle={-35}
                                        textAnchor="end"
                                        tick={{ fontSize: 11, fill: '#333' }}
                                    />
                                    <YAxis
                                        domain={[0, 100]}
                                        ticks={[0, 20, 40, 60, 80, 100]}
                                        tick={{ fontSize: 12, fill: '#666' }}
                                        axisLine={false}
                                        tickLine={false}
                                    />
                                    <Tooltip formatter={(value) => `${value}%`} />
                                    <Legend
                                        verticalAlign="bottom"
                                        align="center"
                                        wrapperStyle={{ paddingTop: '20px' }}
                                    />
                                    <Bar
                                        dataKey="percentComplete"
                                        name="% Complete"
                                        fill="#30b0ff"
                                        radius={[4, 4, 0, 0]}
                                        barSize={32}
                                    />
                                </BarChart>
                            </ResponsiveContainer>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    );
}