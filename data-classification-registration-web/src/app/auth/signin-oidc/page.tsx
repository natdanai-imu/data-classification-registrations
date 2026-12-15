'use client';
import { LoadingOutlined } from '@ant-design/icons';
import { Spin } from 'antd';
import dayjs from 'dayjs';
import { isEmpty } from 'lodash';
import { useRouter } from 'next/navigation';
import { env } from 'next-runtime-env';
import React, { useCallback, useEffect, useState } from 'react';
import { useAuth } from 'react-oidc-context';

type Props = {};

// biome-ignore lint/correctness/noEmptyPattern: <explanation>
export default function SignInOidcPage({ }: Props) {
    const auth = useAuth();
    const router = useRouter();
    const [userOidc, setUserOidc] = useState<any>({});
    const [timeOutLogin, setTimeOutLogin] = useState(false);
    const [loadingStatus, setLoadingStatus] = useState('AAA');

    const onRedirect = () => {
        window.location.href = '/applications/home';
    };

    const getEmploymentDetails = useCallback(async () => {
        setLoadingStatus('Employment AAA');
        const empData = !isEmpty(userOidc) ? userOidc.profile : {};
        localStorage.setItem('employee', JSON.stringify(empData));
        router.replace('/applications/home');
    }, [router.replace, userOidc]);

    useEffect(() => {
        // signInOidc
        if (!auth?.isLoading && auth?.isAuthenticated) {
            // const oidcData = oidcUser ? JSON.parse(oidcUser) : undefined;
            setUserOidc(auth?.user);
        }
        setTimeout(() => {
            setTimeOutLogin(true);
        }, 20000);
    }, [auth?.isLoading, auth?.isAuthenticated, auth?.user]);

    useEffect(() => {
        if (!isEmpty(userOidc)) {
            // console.log('userOidc', userOidc)
            localStorage.setItem(
                `oidc.user:${env('NEXT_PUBLIC_OIDC_DOMAIN')}:${env('NEXT_PUBLIC_OIDC_CLIENT_ID')}`,
                JSON.stringify(userOidc)
            );
            localStorage.setItem('lastLogin', dayjs().toISOString());
            setTimeout(() => {
                getEmploymentDetails();
            }, 300);
            // router.replace("/sls/dashboard");
        }
    }, [userOidc, getEmploymentDetails]);

    return (
        <div className="flex flex-col items-center justify-center" style={{ height: 'calc(100vh - 260px' }}>
            <Spin indicator={<LoadingOutlined style={{ fontSize: 24 }} spin />} />
            <h4>Authenticating {loadingStatus}...</h4>
            {timeOutLogin && (
                <div>
                    <span className={'text-[11px]'}>
                        {/** biome-ignore lint/a11y/noStaticElementInteractions: <explanation> */}
                        {/** biome-ignore lint/a11y/useKeyWithClickEvents: <explanation> */}
                        <span className={'text-primary cursor-pointer underline'} onClick={onRedirect}>
                            Click Here{' '}
                        </span>
                        to Manual Redirect
                    </span>
                </div>
            )}
        </div>
    );
}
