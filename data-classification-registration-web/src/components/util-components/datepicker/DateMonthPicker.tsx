import { DatePicker } from "antd";
import React from "react";
import th from "antd/es/date-picker/locale/th_TH";
import dayjs from "dayjs";
import buddhistEra from "dayjs/plugin/buddhistEra";
import "dayjs/locale/th";
dayjs.extend(buddhistEra);
const { RangePicker } = DatePicker;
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

export default function DateMonthPicker(props: any) {
    return (
        <RangePicker
            popupClassName="dateRangePicker"
            locale={buddhistLocale}
            {...props}
            format={!!props?.format ? props?.format : "MM/BBBB"}
            allowClear={true}
            picker="month"
        />
    );
}
