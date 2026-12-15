'use client';
import React, { createContext, useContext, ReactNode } from 'react';
import { message, Modal } from 'antd';
import { MessageInstance } from "antd/es/message/interface";
import { HookAPI } from "antd/es/modal/useModal";

// Define a type for the context value
interface ModalContextType {
    modalApi: HookAPI;
}

// Create the context with a default value of null
const ModalContext = createContext<ModalContextType | null>(null);

// Define the props type for the MessageProvider component
interface ModalProviderProps {
    children: ReactNode;
}

export const ModalProvider: React.FC<ModalProviderProps> = ({ children }) => {
    const [modalApi, contextHolder] = Modal.useModal();

    return (
        <ModalContext.Provider value={{ modalApi }}>
            {contextHolder}
            {children}
        </ModalContext.Provider>
    );
};

// Create a custom hook to use the message context
export const useModal = (): HookAPI => {
    const context = useContext(ModalContext);
    if (!context) {
        throw new Error('useModal must be used within a ModalProvider');
    }
    return context.modalApi;
};