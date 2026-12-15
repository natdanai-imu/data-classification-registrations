'use client';
import React, { createContext, type ReactNode, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { MiddleApi } from '@/services/middle.service';
import { closeLoadding, openLoaddingFullScreen } from '@/utils/pageLoadding';

export const MasterDataContext = createContext<any>({});

export function useMasterDataContext() {
    const ctx = useContext(MasterDataContext);
    if (!ctx) {
        throw new Error('useMasterDataContext must be used within MasterDataProvider');
    }
    return ctx;
}

type Props = {
    children: ReactNode;
};
const masterList = ['assetgrouptype', 'assettype', 'buildingtype', 'status', 'cautiontype', 'province', 'rooftop', 'address']

const MasterDataProvider = ({ children }: Props) => {
    const [masterData, setmasterData] = useState<any>();
    const value: any = useMemo(() => ({ ...masterData }), [masterData]);
    const [isLoadMaster, setIsLoadMaster] = useState(false);


    const loadMaster = useCallback(async () => {
        const masterDataLocalStore = localStorage.getItem('master');
        if (masterDataLocalStore) {
            setmasterData(JSON.parse(masterDataLocalStore));
            setIsLoadMaster(true);
            return;
        }
        openLoaddingFullScreen('Master Loading');
        try {
            const results = await Promise.all(
                masterList.map(async (item) => {
                    const res = await MiddleApi(`/api/api/master/${item}`, { method: 'GET' });
                    return { key: item, data: res?.success ? res.data : [] };
                })
            );
            console.log("results:", results)
            const masterDataRes = results.reduce((acc: any, cur) => {
                acc[cur.key] = cur.data;
                return acc;
            }, {});
            setmasterData(masterDataRes);
            localStorage.setItem('master', JSON.stringify(masterDataRes));
            setIsLoadMaster(true);
        } finally {
            closeLoadding();
        }
    }, []);

    React.useEffect(() => {
        loadMaster();
    }, [loadMaster]);

    return <MasterDataContext.Provider value={value}>{isLoadMaster ? children : <></>}</MasterDataContext.Provider>;
};

export default MasterDataProvider;