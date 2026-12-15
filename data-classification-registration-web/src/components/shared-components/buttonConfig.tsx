import React from 'react';
import { EditOutlined, DeleteOutlined } from '@ant-design/icons';

export interface ActionButtonConfig {
    key: string;
    label: string;
    icon?: React.ReactNode;
    permission?: string;
    roles?: string[];
    excludeRoles?: string[];
    style: React.CSSProperties;
    danger?: boolean;
    shouldShowByStatus: (status: string) => boolean;
    dynamicProps?: (status: string) => { label?: string; style?: React.CSSProperties };
}

export const viewDetailButtons: ActionButtonConfig[] = [
    {
        key: 'edit',
        label: 'แก้ไขข้อมูล',
        roles: ['Maker', 'Checker', 'Admin'],
        style: { backgroundColor: '#003399', color: '#ffffff', borderRadius: '6px', height: '40px', width: '110px', fontWeight: 500, border: 'none' },
        shouldShowByStatus: (status: string) => ['ma01', 'ma02', 'ma03'].includes(String(status || '').toLowerCase())
    },
    {
        key: 'delete',
        label: 'ลบข้อมูล',
        roles: ['Admin', 'Checker', 'Maker'],
        excludeRoles: ['Auditor', 'BUHead'],
        danger: true,
        style: { backgroundColor: '#c9252c', color: '#ffffff', borderRadius: '6px', height: '40px', width: '110px', fontWeight: 500, border: 'none' },
        shouldShowByStatus: (status: string) => {
            const currentStatus = String(status || '').toLowerCase();
            const excludeStatuses = ['bu01', 'bu02', 'bu03', 'ds01', 'ds02', 'ds03', 'ds04'];

            return !excludeStatuses.includes(currentStatus);
        }
    },
    {
        key: 'view_approval',
        label: 'ดูรายละเอียด',
        roles: ['Maker', 'Checker', 'BUHead', 'Admin'],
        excludeRoles: ['Auditor'],
        style: { backgroundColor: '#003399', color: '#ffffff', borderRadius: '6px', height: '40px', width: '110px', fontWeight: 500, border: 'none' },
        shouldShowByStatus: () => true,
        dynamicProps: (status: string) => {
            const isDraftGroup = ['ma01', 'ma02', 'ma03'].includes(String(status || '').toLowerCase());
            return {
                label: isDraftGroup ? 'ดูรายละเอียด' : 'ดูรายละเอียดเพิ่มเติม',
                style: { width: isDraftGroup ? '110px' : '160px' }
            };
        }
    }
];