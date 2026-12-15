import { createSlice, PayloadAction } from "@reduxjs/toolkit"

type InitialState = {
    value: responsiveState;
}

type responsiveState = {
    labelCol: {
        xs: { span: number },
        sm: { span: number },
        md: { span: number },
        lg: { span: number }
    },
    wrapperCol: {
        xs: { span: number },
        sm: { span: number },
        md: { span: number },
        lg: { span: number }
    },
}

const initialState = {
    value: {
        labelCol: { xs: { span: 24 }, sm: { span: 12 }, md: { span: 8 }, lg: { span: 8 } },
        wrapperCol: { xs: { span: 24 }, sm: { span: 12 }, md: { span: 16 }, lg: { span: 16 } },
    } as responsiveState,
} as InitialState;

export const responsive = createSlice({
    name: "responsive",
    initialState,
    reducers: {
        defaultValueLayout: () => {
            return {
                value: {
                    labelCol: { xs: { span: 24 }, sm: { span: 12 }, md: { span: 8 }, lg: { span: 8 } },
                    wrapperCol: { xs: { span: 24 }, sm: { span: 12 }, md: { span: 16 }, lg: { span: 16 } },
                }
            }
        }
    }
})

export const { defaultValueLayout } = responsive.actions;
export default responsive.reducer;