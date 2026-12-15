import { createSlice } from '@reduxjs/toolkit'
import type { PayloadAction } from '@reduxjs/toolkit'

export type ApplicationMode = {
    mode: "EDIT" | "INQUIRY" | "DOC_REVIEW" | "REVIEW";
    isLock?: boolean;
}

const initialState: ApplicationMode = typeof window !== 'undefined' ? JSON.parse(sessionStorage.getItem("applicationMode") || `{}`) : {
    mode: "EDIT"
};

export const applicationModeSlice = createSlice({
    name: 'applicationMode',
    initialState,
    reducers: {
        setApplicationMode: (state, action: PayloadAction<ApplicationMode>) => {
            return action.payload;
        }
    },
});

// Action creators are generated for each case reducer function
export const { setApplicationMode } = applicationModeSlice.actions

export default applicationModeSlice.reducer
