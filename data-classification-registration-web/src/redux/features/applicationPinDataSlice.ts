import { createSlice } from '@reduxjs/toolkit'
import type { PayloadAction } from '@reduxjs/toolkit'


const initialState: any = typeof window !== 'undefined' ? JSON.parse(sessionStorage.getItem("applicationPinData") || `{}`) : {}
// newPin,newPinSave,view,edit, polygonArea, plotpolygonArea, circleArea, plotCircleArea
export const applicationPinDataSlice = createSlice({
    name: 'applicationPinData',
    initialState,
    reducers: {
        setApplicationPinData: (state, action: PayloadAction<any>) => {
            return action.payload;
        }
    },
});

// Action creators are generated for each case reducer function
export const { setApplicationPinData } = applicationPinDataSlice.actions

export default applicationPinDataSlice.reducer
