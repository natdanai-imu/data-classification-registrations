import dayjs from "dayjs";

const revertToObject = (nestedObject: any, prefix = '') => {
    const result: any = {};
    for (const key in nestedObject) {
        const value = nestedObject[key];
        const newKey = prefix ? `${prefix}.${key}` : key;

        if (typeof value === 'object' && value !== null && !value?.code) {
            Object.assign(result, revertToObject(value, newKey));
        } else {
            result[newKey] = value;
        }
    }

    return result;
};

const validateDate = (dateTime: any) => {
    const regex = /^\d{4}-(?:0[1-9]|1[0-2])-(?:[0-2][1-9]|[1-3]0|3[01])T(?:[0-1][0-9]|2[0-3])(?::[0-6]\d)(?::[0-6]\d)?(?:\.\d{3})?(?:[+-][0-2]\d:[0-5]\d|Z)?$/;
    return regex.test(dateTime);
};

export const getValueFillForm = (valueBase: any) => {
    const value = revertToObject(valueBase);
    const convertType: any = {}
    for (const key in value) {
        const type = typeof value[key];
        if (!value[key]) convertType[key] = value[key];
        else if (type === 'string') {
            if (validateDate(value[key])) {
                // if (value[key].length > 8 && !isNaN(Date.parse(value[key]))) {
                convertType[key] = dayjs(value[key]);
            } else {
                convertType[key] = value[key];
            }
        } else if (type === "object") {
            if (!Array.isArray(value[key]) && !value[key]?.code) {
                // let valueTwoLevel;
                // for (const key2 in value[key]) {
                //     convertType[key + "." + key2] = convertFillValue(value[key][key2]);
                // }
            } else {
                convertType[key] = JSON.stringify(value[key]);
            }
        }
        else convertType[key] = value[key];
    }
    return convertType;
}

export const getValueFillFormWithArrayObject = (valueBase: any) => {
    const value = valueBase;
    const convertType: any = {}
    for (const key in value) {
        const type = typeof value[key];
        if (!value[key]) convertType[key] = value[key];
        else if (type === 'string') {
            if (validateDate(value[key])) {
            // if (value[key].length > 8 && !isNaN(Date.parse(value[key]))) {
                convertType[key] = dayjs(value[key]);
            } else {
                convertType[key] = value[key];
            }
        } else if (value[key] instanceof Array) {
            if (value[key]?.length > 0) {
                convertType[key] = value[key].map((x: any) => JSON.stringify(x))
            }
            else {
                convertType[key] = value[key]
            }
        }
        else if (type === "object") {
            if (!(value[key].hasOwnProperty("code") || value[key].hasOwnProperty("name"))) {
                convertType[key] = value[key];
            }
            else if (!Array.isArray(value[key]) && !value[key]?.code) {
            }
            else {
                convertType[key] = JSON.stringify(value[key]);
            }
        }
        else convertType[key] = value[key];
    }
    return convertType;
}

// const convertFillValue = (value: any) => {
//     const type = typeof value;
//     if (!value) return value;
//     else if (type === 'string') {
//         if (value.length > 8 && !isNaN(Date.parse(value))) {
//             return dayjs(value);
//         } else {
//             return value;
//         }
//     } else if (type === "object") {
//         return JSON.stringify(value);
//     }
//     else return value;
// }

const isJSONString = (str: string) => {
    try {
        JSON.parse(str);
        return true;
    } catch (e) {
        return false;
    }
}

const convertValue = (value: any) => {
    const type = typeof value;
    if (!isNaN(parseFloat(value)) && isFinite(value)) {
        return value;
    } else if (type === 'string') {
        if (isJSONString(value)) {
            return JSON.parse(value);
        } else {
            return value;
        }
    } else {
        return value;
    }
}

export const getValueForm = (value: any) => {
    const convertType: any = {};
    for (const key in value) {
        if (key.includes(".")) {
            const keys = key.split('.');
            let current = convertType;
            for (let i = 0; i < keys.length; i++) {
                const k = keys[i];
                if (i === keys.length - 1) {
                    current[k] = convertValue(value[key]);
                } else {
                    current[k] = current[k] || {};
                    current = current[k];
                }
            }

        }
        else if (value[key] instanceof Array) {
            if (value[key]?.length > 0) {
                convertType[key] = value[key].map((x: any) => convertValue(x))
            }
            else {
                convertType[key] = value[key]
            }
        }
        else {
            convertType[key] = convertValue(value[key]);
        }
    }
    return convertType;
}

export const removeNullValues = (obj: any) => {
    const newObj: any = {};
    for (const [key, value] of Object.entries(obj)) {
        if (value !== null && typeof value === 'object' && !Array.isArray(value)) {
            newObj[key] = removeNullValues(value); // Recursively remove null values from nested objects
        } else if (value !== null) {
            newObj[key] = value;
        }
    }
    return newObj;
}