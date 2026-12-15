export const filterOptionDefault = (input: string, option?: { label: string; value: string; children: string }) => {
    return (option?.label ?? option?.children ?? "").toLowerCase().includes(input.toLowerCase());
}
