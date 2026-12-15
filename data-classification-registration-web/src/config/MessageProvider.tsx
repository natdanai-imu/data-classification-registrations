'use client';
import React, { createContext, useContext, ReactNode } from 'react';
import { message } from 'antd';
import { MessageInstance } from "antd/es/message/interface";

// Define a type for the context value
interface MessageContextType {
    messageApi: MessageInstance;
}

// Create the context with a default value of null
const MessageContext = createContext<MessageContextType | null>(null);

// Define the props type for the MessageProvider component
interface MessageProviderProps {
    children: ReactNode;
}

export const MessageProvider: React.FC<MessageProviderProps> = ({ children }) => {
    const [messageApi, contextHolder] = message.useMessage();

    return (
        <MessageContext.Provider value={{ messageApi }}>
            {contextHolder}
            {children}
        </MessageContext.Provider>
    );
};

// Create a custom hook to use the message context
export const useMessage = (): MessageInstance => {
    const context = useContext(MessageContext);
    if (!context) {
        throw new Error('useMessage must be used within a MessageProvider');
    }
    return context.messageApi;
};