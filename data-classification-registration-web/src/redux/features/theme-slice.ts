import { createSlice, PayloadAction } from "@reduxjs/toolkit"

type InitialState = {
    value: ThemeState;
}

type ThemeState = {
    navCollapsed?: boolean;
    navMobile?: boolean;
}

const initialState = typeof window !== 'undefined' ? JSON.parse(localStorage.getItem("theme") || `{}`) : {};

export const themeSlice = createSlice({
    name: "theme",
    initialState,
    reducers: {
        toggleNav: (_state:any, action: PayloadAction<any>) => {
            return {
                value: {
                    navCollapsed: action.payload
                }
            };
        },
        toggleNavMobile: (_state:any, action: PayloadAction<any>) => {
            return {
                value: {
                    navMobile: action.payload
                }
            };
        },
    }
})

export const { toggleNav, toggleNavMobile } = themeSlice.actions;
export default themeSlice.reducer;