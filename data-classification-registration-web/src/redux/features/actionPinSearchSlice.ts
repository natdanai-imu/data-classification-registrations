import { createSlice } from '@reduxjs/toolkit'
import type { PayloadAction } from '@reduxjs/toolkit'


const initialState: any = typeof window !== 'undefined' ? JSON.parse(sessionStorage.getItem("actionPinSearch") || `{}`) : {}

export const actionPinSearchSlice = createSlice({
    name: 'actionPinSearch',
    initialState,
    reducers: {
        setactionPinSearch: (state, action: PayloadAction<any>) => {
            return action.payload;
        }
    },
});

// Action creators are generated for each case reducer function
export const { setactionPinSearch } = actionPinSearchSlice.actions

export default actionPinSearchSlice.reducer