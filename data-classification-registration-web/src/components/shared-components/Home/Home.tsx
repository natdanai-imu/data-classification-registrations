'use client';
import { LogoutOutlined, UserOutlined } from '@ant-design/icons';
import { Avatar, Button, Card, Divider, Flex, Tag } from 'antd';
import React, { useState } from 'react';
import { useAuth } from 'react-oidc-context';
import { useAuthUserContext } from '@/config/AuthUserContext';
import { useAuth2 } from '@/config/Auth2Context';
import { isAuth2Enabled } from '@/config/authConfig';
import { AlertError } from '@/utils/alert';
import { openLoadding } from '@/utils/pageLoadding';
import Swal from 'sweetalert2';

export default function Dashboard() {
    const { profile: oidcProfile } = useAuthUserContext();
    const auth2 = useAuth2();
    const auth = useAuth();

    // ใน AUTH2 mode ใช้ข้อมูลจาก Auth2Context แทน OIDC
    const profile = isAuth2Enabled()
        ? {
            name_th: auth2.user?.name || '-',
            name_en: null,
            employee_code: auth2.user?.username || '-',
            department_name_th: auth2.user?.departmentCode || '-',
            position_name: '-',
            role: auth2.user?.role || '-',
        }
        : oidcProfile;

    React.useEffect(() => {
        console.log('profile', profile);
    }, [profile]);

    return (
        <>
            <Card
                className="shadow-sm bg-white/50 backdrop-blur-sm hover:shadow-md transition-all duration-200 bg-cover"
                variant="outlined"
                styles={{
                    body: { padding: '12px 16px' },
                }}
            >
                <Flex align="center" gap={8} className="w-full">
                    {/* Avatar */}
                    <Avatar
                        size={59}
                        alt={profile?.name_th}
                        className="border border-slate-200 shadow-sm"
                    >
                        {profile?.name_th ? profile?.name_th[0] : '-'}
                    </Avatar>
                    {/* Profile Info */}
                    <div className="flex-1 leading-tight">
                        <h4 className="text-[24px] text-slate-800 mb-[2px]">
                            {profile?.name_th || '-'}
                        </h4>
                        <div className="text-[14px] text-slate-600 space-y-[1px]">
                            <p style={{ margin: 5 }}>
                                <span className="text-slate-500">User ID:</span>{' '}
                                <span className="uppercase">{profile?.employee_code || '-'}</span>
                            </p>
                            <p style={{ margin: 5 }}>
                                <span className="text-slate-500">Department:</span>{' '}
                                <span className="uppercase">{profile?.department_name_th || '-'}</span>
                            </p>
                            <p style={{ margin: 5 }}>
                                <span className="text-slate-500">Position:</span>{' '}
                                <span className="uppercase">{profile?.position_name || '-'}</span>
                            </p>
                            <p style={{ margin: 5 }}>
                                <span className="text-slate-500">Role:</span>{' '}
                                <Tag color="blue" className="uppercase m-0">{profile?.role || '-'}</Tag>
                            </p>
                        </div>
                    </div>
                </Flex>
            </Card>
        </>
    );
}


