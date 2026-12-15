import { DatePicker } from "antd";
import React from "react";
import th from "antd/es/date-picker/locale/th_TH";
import dayjs from "dayjs";
import buddhistEra from "dayjs/plugin/buddhistEra";
import "dayjs/locale/th";
dayjs.extend(buddhistEra);

type Props = {};

// Component level locale
const buddhistLocale: typeof th = {
    ...th,
    lang: {
        ...th.lang,
        fieldDateFormat: "BBBB-MM-DD",
        fieldDateTimeFormat: "BBBB-MM-DD HH:mm:ss",
        yearFormat: "BBBB",
        cellYearFormat: "BBBB",
    },
};

export default function DateTimePickerBE(props: any) {
    return (
        <DatePicker
            showTime
            locale={buddhistLocale}
            {...props}
            format={!!props?.format ? props?.format : "DD/MM/BBBB HH:mm:ss"}
        />
    );
}
