import { configureStore } from '@reduxjs/toolkit';
import themeSlice from '../features/theme-slice';
import applicationModeSlice from "@/redux/features/applicationModeSlice";
import applicationPinDataSlice from "@/redux/features/applicationPinDataSlice";
import actionPinSlice from "@/redux/features/actionPinSlice";
import actionPinSearchSlice from "@/redux/features/actionPinSearchSlice";
import applicationPermissionSlice from "@/redux/features/applicationPermissionSlice";

export const makeStore = () => {
  return configureStore({
    reducer: {
      theme: themeSlice,
      applicationMode: applicationModeSlice,
      applicationPinData: applicationPinDataSlice,
      actionPin: actionPinSlice,
      actionPinSearch: actionPinSearchSlice,
      applicationPermission: applicationPermissionSlice,
    },
    middleware: (getDefaultMiddleware) => getDefaultMiddleware()
      .concat(applicationModeMiddleware)
      .concat(applicationPermission)
    // Note: you can include options in the argument of the getDefaultMiddleware function call.
    // middleware: (getDefaultMiddleware) => getDefaultMiddleware().concat(applicationMiddleware)

  })
}

const applicationPermission = (store: any) => (next: any) => (action: any) => {
  const result = next(action);
  if (action.type?.startsWith('applicationPermission/')) {
    const applicationMode = store.getState().applicationPermission;
    if (typeof window !== 'undefined') {
      sessionStorage.setItem('applicationPermission', JSON.stringify(applicationMode))
    }
  }
};

const applicationModeMiddleware = (store: any) => (next: any) => (action: any) => {
  const result = next(action);
  if (action.type?.startsWith('applicationMode/')) {
    const applicationMode = store.getState().applicationMode;
    if (typeof window !== 'undefined') {
      sessionStorage.setItem('applicationMode', JSON.stringify(applicationMode))
    }
  }
};

// Infer the type of makeStore
export type AppStore = ReturnType<typeof makeStore>
// Infer the `RootState` and `AppDispatch` types from the store itself
export type RootState = ReturnType<AppStore['getState']>
export type AppDispatch = AppStore['dispatch']