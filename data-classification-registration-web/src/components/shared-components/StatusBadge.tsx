import React from 'react';
import { Button, Tag } from 'antd';

export const statusMeta: Record<string, { color: string; textColor: string; text: string }> = {
    ma01: { color: '#E3ECFF', textColor: '#145484', text: 'แบบร่าง' },
    ma02: { color: '#E0CAF64D', textColor: '#501988', text: 'ผู้ตรวจสอบส่งกลับให้แก้ไข' },
    ma03: { color: '#E0CAF64D', textColor: '#501988', text: 'หัวหน้างานส่งกลับให้แก้ไข' },
    ck01: { color: '#FFF3E1', textColor: '#925D09', text: 'อยู่ระหว่างตรวจสอบโดยผู้ตรวจสอบ' },
    ck02: { color: '#FCEFEF', textColor: '#CF1322', text: 'ไม่อนุมัติโดยผู้ตรวจสอบ' },
    ck03: { color: '#E0CAF64D', textColor: '#501988', text: 'ผู้ตรวจสอบส่งกลับให้แก้ไข' },
    bu01: { color: '#FFF3E1', textColor: '#925D09', text: 'อยู่ระหว่างตรวจสอบโดยหัวหน้างาน' },
    bu02: { color: '#E7F4EA', textColor: '#146F29', text: 'อนุมัติ' },
    bu03: { color: '#FCEFEF', textColor: '#9F1E1E', text: 'ไม่อนุมัติโดยหัวหน้างาน' },
    draft: { color: '#EEEEEE', textColor: '#666666', text: 'Draft' },
};

export const destructionStatusMeta: Record<string, { color: string; textColor: string; text: string }> = {
    ds01: { color: '#FEFFE6', textColor: '#73D13D', text: 'อยู่ระหว่างตรวจสอบโดยผู้ตรวจสอบ' },
    ds02: { color: '#FEFFE6', textColor: '#73D13D', text: 'อยู่ระหว่างตรวจสอบโดยหัวหน้างาน' },
    ds03: { color: '#E0CAF64D', textColor: '#501988', text: 'ตีกลับโดยผู้ตรวจสอบ' },
    ds04: { color: '#E0CAF64D', textColor: '#501988', text: 'ตีกลับโดยหัวหน้างาน' },
    ds05: { color: '#E3ECFF', textColor: '#145484', text: 'รอส่งหลักฐาน' },
    destroyed: { color: '#E7F4EA', textColor: '#146F29', text: 'ทำลายสำเร็จ' },
    rejected: { color: '#FCEFEF', textColor: '#CF1322', text: 'ไม่อนุมัติ' },
    "null": { color: '#EEEEEE', textColor: '#666666', text: 'Draft' },
};


interface StatusBadgeProps {
    statusKey?: string;
    style?: React.CSSProperties;
}

export default function StatusBadge({ statusKey = 'draft', style }: StatusBadgeProps) {
    const key = statusKey.toLowerCase();
    const currentStatus = statusMeta[key] || statusMeta['draft'];

    return (
        <Tag
            style={{
                borderRadius: '12px',
                padding: '2px 16px',
                backgroundColor: currentStatus.color,
                color: currentStatus.textColor,
                fontSize: '12px',
                margin: 0,
                cursor: 'default',
                ...style,
            }}
        >
            {currentStatus.text}
        </Tag>
    );
}

export function DestructionStatusBadge({ statusKey = 'ds01', style }: StatusBadgeProps) {
    const key = (statusKey || 'draft').toString().toLowerCase();
    const currentStatus = destructionStatusMeta[key] || destructionStatusMeta['draft'] || { color: '#EEEEEE', textColor: '#666666', text: 'Draft' };
    return (
        <Tag
            style={{
                borderRadius: '12px',
                padding: '2px 16px',
                backgroundColor: 'transparent',
                color: currentStatus.textColor,
                fontSize: '12px',
                margin: 0,
                cursor: 'default',
                ...style,
            }}
        >
            {currentStatus.text}
        </Tag>
    );
}

const scheduleStatusConfig: Record<string, { label: string; bgColor: string; borderColor: string; color: string }> = {
    pending: { label: 'ก่อนถึงกำหนด', bgColor: '#fffbe6', borderColor: '#ffe58f', color: '#d46b08' },
    overdue: { label: 'เกินกำหนด', bgColor: '#f5f5f5', borderColor: '#d9d9d9', color: '#595959' },
    expired: { label: 'ถึงกำหนด', bgColor: '#e6f7ff', borderColor: '#91d5ff', color: '#0050b3' },
};

interface ScheduleStatusBadgeProps {
    status?: string;
    style?: React.CSSProperties;
}

export function ScheduleStatusBadge({ status = '', style }: ScheduleStatusBadgeProps) {
    const key = status.toLowerCase();
    const config = scheduleStatusConfig[key];

    if (config) {
        return (
            <Tag
                style={{
                    borderRadius: '12px',
                    padding: '2px 16px',
                    backgroundColor: config.bgColor,
                    color: config.color,
                    fontSize: '12px',
                    margin: 0,
                    ...style,
                }}
            >
                {config.label}
            </Tag>
        );
    }

    return (
        <Tag style={{ borderRadius: '12px', padding: '2px 16px', backgroundColor: '#f0f0f0', color: '#333', fontSize: '12px', margin: 0, ...style }}>
            {status || '-'}
        </Tag>
    );
}