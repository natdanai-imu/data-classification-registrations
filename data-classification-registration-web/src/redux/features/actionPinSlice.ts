import { createSlice } from '@reduxjs/toolkit'
import type { PayloadAction } from '@reduxjs/toolkit'


const initialState: any = typeof window !== 'undefined' ? JSON.parse(sessionStorage.getItem("actionPin") || `{}`) : {}
// actionPinSlice.mode ==> clickMapAddPin,clickRoute,clickDisplacement,clickArea,clickCircle
export const actionPinSlice = createSlice({
    name: 'actionPin',
    initialState,
    reducers: {
        setactionPin: (state, action: PayloadAction<any>) => {
            return action.payload;
        }
    },
});

// Action creators are generated for each case reducer function
export const { setactionPin } = actionPinSlice.actions

export default actionPinSlice.reducer
