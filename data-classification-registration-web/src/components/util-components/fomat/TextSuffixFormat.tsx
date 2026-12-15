import React from "react";
import {Typography} from "antd";

const {Text} = Typography;

type Props = {
    children?: string;
};

export default function TextSuffixFormat({children}: Props) {
    return (
        <p
            title={children}
            style={{
                whiteSpace: "nowrap",
                overflow: "hidden",
                textOverflow: "ellipsis",
                margin: 0,
                // width: '60%'
            }}
        >
                <Text>{children}</Text>
        </p>
    );
}
