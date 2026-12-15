import React from "react";

type Props = {
    value?: number;
};

export default function BinaryToMbFormat({ value = 1 }: Props) {
    const convertToMB = () => {
        const mbValue = value / (1024 * 1024);
        return mbValue.toFixed(2); // Round to 2 decimal places
    };

    return <span>{convertToMB()}</span>;
}
