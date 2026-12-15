import { createSlice } from '@reduxjs/toolkit'
import type { PayloadAction } from '@reduxjs/toolkit'

const permissionsList = [
    "approve",
    "create",
    "delete",
    "edit",
    "view"
] as const;

export type PermissionObject = typeof permissionsList[number];

export type ApplicationPermission = {
    [K in PermissionObject]: boolean;
};

type PermissionPayload = {
    permissions: any[];
}


const initialState: ApplicationPermission = typeof window !== 'undefined' ? JSON.parse(sessionStorage.getItem("applicationPermission") || `{}`) : {}

export const applicationPermissionSlice = createSlice({
    name: 'applicationPermission',
    initialState,
    reducers: {
        setApplicationPermission: (state, action: PayloadAction<PermissionPayload>) => {
            let mapPermission = action.payload.permissions.reduce((acc, permission) => {
                let shortPermission = permission.replace("appraisal-map.", "");
                shortPermission = shortPermission.replace("appraisal-map.", "");
                acc[shortPermission] = true;
                return acc;
            }, {} as ApplicationPermission);
            return mapPermission;
        }
    },
});

// Action creators are generated for each case reducer function
export const { setApplicationPermission } = applicationPermissionSlice.actions

export default applicationPermissionSlice.reducer
