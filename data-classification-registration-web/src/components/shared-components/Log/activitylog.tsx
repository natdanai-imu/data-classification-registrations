"use client";
import React, { useState, useEffect } from 'react';
import { Table, Input, Button, Tag, Space, Pagination, message} from 'antd';
import { LeftOutlined, RightOutlined, DoubleLeftOutlined, DoubleRightOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';

interface ActivityLogApiType {
    _id: string | { $oid: string };
    assetId: string;
    oldValue: string;
    newValue: string;
    date: string | { $date: { $numberLong: string } | string };
    user: string;
    activity: string;
    pageFunction: string;
    result: string;
    remark: string;
    timestamp: string | { $date: string };
    department?: string;
}

export default function ActivityLog() {
    const [searchText, setSearchText] = useState('');
    const [loading, setLoading] = useState<boolean>(false);
    const [data, setData] = useState<ActivityLogApiType[]>([]);
    const [filteredData, setFilteredData] = useState<ActivityLogApiType[]>([]);
    
    const [currentPage, setCurrentPage] = useState<number>(1);
    const pageSize = 12;

    const fetchActivityLogs = async () => {
        setLoading(true);
        try {
            const response = await fetch('/api/AuditLog/activity');
            if (!response.ok) {
                throw new Error('Network response was not ok');
            }
            const result = await response.json();
            const logData = Array.isArray(result) ? result : result.data || [];
            setData(logData);
            setFilteredData(logData);
        } catch (error) {
            console.error("Error fetching activity logs:", error);
            message.error("ไม่สามารถดึงข้อมูลบันทึกกิจกรรมได้");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchActivityLogs();
    }, []);

    const getMongoValue = (field: any): string => {
        if (!field) return '-';
        if (typeof field === 'string') return field;
        if (typeof field === 'object') {
            if (field.$oid) return field.$oid;
            if (field.$date) {
                if (typeof field.$date === 'string') return field.$date;
                if (typeof field.$date === 'object' && field.$date.$numberLong) {
                    return field.$date.$numberLong;
                }
            }
        }
        return '-';
    };

    const handleSearch = () => {
        setCurrentPage(1); // รีเซ็ตกลับไปหน้าแรกเมื่อกดค้นหา
        if (!searchText) {
            setFilteredData(data);
            return;
        }
        const lowerSearch = searchText.toLowerCase();
        const filtered = data.filter((item) => {
            const asset = item.assetId || '';
            const usr = item.user || '';
            const act = item.activity || '';
            const rem = item.remark || '';

            return asset.toLowerCase().includes(lowerSearch) ||
                usr.toLowerCase().includes(lowerSearch) ||
                act.toLowerCase().includes(lowerSearch) ||
                rem.toLowerCase().includes(lowerSearch);
        });
        setFilteredData(filtered);
    };

    const formatDate = (rawDate: any) => {
        const dateStr = getMongoValue(rawDate);
        if (!dateStr || dateStr === '-' || dateStr.startsWith('0001') || dateStr.startsWith('-')) return '-';
        try {
            const date = new Date(dateStr);
            if (isNaN(date.getTime())) return '-';
            const formatted = date.toLocaleString('en-GB', {
                year: 'numeric',
                month: '2-digit',
                day: '2-digit',
                hour: '2-digit',
                minute: '2-digit',
                hour12: false
            });
            return formatted.replace(',', '');
        } catch {
            return dateStr;
        }
    };

    const renderStatusTag = (statusText: string) => {
        if (!statusText) return '-';
        let color = '';
        let textColor = '';

        if (statusText === 'Success' || statusText === 'สำเร็จ' || statusText === 'อนุมัติแล้ว') {
            color = '#f6ffed'; textColor = '#389e0d';
        } else if (statusText === 'Pending' || statusText === 'รออนุมัติ') {
            color = '#fffbe6'; textColor = '#d46b08';
        } else if (statusText === 'Failed' || statusText === 'ตีกลับ') {
            color = '#fff0f6'; textColor = '#cf1322';
        } else {
            color = '#f9f0ff'; textColor = '#722ed1';
        }

        return (
            <Tag
                style={{
                    backgroundColor: color,
                    color: textColor,
                    borderColor: 'transparent',
                    borderRadius: '12px',
                    padding: '2px 12px',
                    textAlign: 'center',
                    fontWeight: 500
                }}
            >
                {statusText === 'Success' ? 'สำเร็จ' : statusText}
            </Tag>
        );
    };

    const columns: ColumnsType<ActivityLogApiType> = [
        {
            title: 'Asset ID',
            dataIndex: 'assetId',
            key: 'assetId',
            align: 'center',
            width: 130,
            render: (val) => val || '-'
        },
        {
            title: 'Old Value',
            dataIndex: 'oldValue',
            key: 'oldValue',
            align: 'center',
            ellipsis: { showTitle: true },
            width: 110,
            render: (val) => val || '-'
        },
        {
            title: 'New Value',
            dataIndex: 'newValue',
            key: 'newValue',
            align: 'center',
            ellipsis: { showTitle: true },
            width: 150,
            render: (val) => val || '-'
        },
        {
            title: 'วันที่',
            dataIndex: 'timestamp',
            key: 'timestamp',
            align: 'center',
            width: 160, 
            render: (ts) => (
                <span style={{ whiteSpace: 'nowrap' }}>
                    {formatDate(ts)}
                </span>
            )
        },
        {
            title: 'ผู้ใช้งาน',
            dataIndex: 'user',
            key: 'user',
            align: 'center',
            ellipsis: { showTitle: true },
            width: 150,
            render: (val) => val || '-'
        },
        {
            title: 'สถานะ',
            dataIndex: 'result',
            key: 'statusTag',
            align: 'center',
            width: 110,
            render: (result) => renderStatusTag(result)
        },
        {
            title: 'กิจกรรม',
            dataIndex: 'activity',
            key: 'activity',
            align: 'center',
            ellipsis: { showTitle: true },
            width: 120,
            render: (text: string) => {
                if (!text) return '-';
                return text.trim().split(' ')[0];
            }
        },
        {
            title: 'หน้า/ฟังก์ชัน',
            dataIndex: 'pageFunction',
            key: 'pageFunction',
            align: 'center',
            ellipsis: { showTitle: true },
            width: 140,
            render: (val) => val || '-'
        },
        {
            title: 'ผลลัพธ์',
            dataIndex: 'result',
            key: 'result',
            align: 'center',
            width: 100,
            render: (res) => res === 'Success' ? 'สำเร็จ' : (res || '-')
        },
        {
            title: 'หมายเหตุ',
            dataIndex: 'remark',
            key: 'remark',
            ellipsis: { showTitle: true },
            width: 250,
            render: (val) => val || '-'
        },
    ];

    // ตัดข้อมูลสำหรับแสดงตามหน้าปัจจุบัน (Client-side Pagination)
    const paginatedData = filteredData.slice(
        (currentPage - 1) * pageSize,
        currentPage * pageSize
    );

    return (
        <div>
            <div 
                style={{ 
                    display: 'flex', 
                    justifyContent: 'flex-end', 
                    alignItems: 'center', 
                    padding: '16px 24px',
                    borderBottom: '1px solid #f0f0f0'
                }}
            >
                <Space>
                    <Input
                        placeholder="กรุณาระบุ"
                        value={searchText}
                        onChange={(e) => setSearchText(e.target.value)}
                        onPressEnter={handleSearch}
                        style={{ width: 250, borderRadius: '4px' }}
                        allowClear
                    />
                    <Button
                        type="primary"
                        onClick={handleSearch}
                        style={{ backgroundColor: '#003a8c', borderRadius: '4px' }}
                    >
                        ค้นหา
                    </Button>
                </Space>
            </div>

            <div>
    <Table
        columns={columns}
        dataSource={paginatedData}
        rowKey={(record) => {
            const id = getMongoValue(record._id);
            if (id && id !== '-') return id;
            const ts = getMongoValue(record.timestamp);
            return `${record.assetId || 'asset'}-${ts}-${record.user || 'user'}`;
        }}
        loading={loading}
        bordered
        scroll={{ x: 1400 }}
        pagination={false}
        /* ส่วนชั้นที่ 1: แถบ Footer ในตาราง */
        footer={() => (
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <span style={{ color: '#262626' }}>
                    แสดงจำนวนแถว: {paginatedData.length}
                </span>
                
                <Pagination
                    current={currentPage}
                    pageSize={pageSize}
                    total={filteredData.length}
                    onChange={(page) => setCurrentPage(page)}
                    showSizeChanger={false}
                    itemRender={(current, type, originalElement) => {
                        if (type === 'prev') return <Button icon={<LeftOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
                        if (type === 'next') return <Button icon={<RightOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
                        if (type === 'jump-prev') return <Button icon={<DoubleLeftOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
                        if (type === 'jump-next') return <Button icon={<DoubleRightOutlined />} type="text" style={{ color: '#bfbfbf' }} />;
                        if (type === 'page') {
                            return <span style={{ padding: '0 4px' }}>{current}</span>;
                        }
                        return originalElement;
                    }}
                />
            </div>
        )}
    />

    {/* ส่วนชั้นที่ 2: แสดงผลลัพธ์ทั้งหมด ใต้ตารางฝั่งขวา */}
    <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: '12px' }}>
        <span style={{ color: '#8c8c8c', fontSize: '14px' }}>
            ผลลัพธ์ทั้งหมด {filteredData.length} รายการ
        </span>
    </div>
</div>
        </div>
    );
}