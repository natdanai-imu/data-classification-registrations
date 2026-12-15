import { ThemeConfig } from "antd";

export const baseTheme: ThemeConfig = {
    token: {
      colorPrimary: "#033ca6",
      colorInfo: "#033ca6",
      fontFamily: "Kanit, NotoSansThai, system-ui, sans-serif",
      lineHeight: 1.6,
    },
    components: {
      Layout: {
        bodyBg: '#f9fbfd',
        siderBg: '#fff',
        headerBg: '#fff',
        headerHeight: 50,
        headerPadding: '0px 10px',
      },
      Menu: {
        colorText: '#455560',
        itemSelectedColor: '#033ca6',
        itemSelectedBg: '#e6f4ff'
      },
      Card: {
        colorTextHeading: '#1a3353'
      },
      Result: {
        iconFontSize: 52
      },
      Modal: {
        colorPrimary: "#033ca6",
      },
      Table: {
        fontFamily: "Kanit, NotoSansThai, system-ui, sans-serif",
        colorTextHeading: "#455560",
      },
      Form: {
        labelFontSize: 13,
        verticalLabelPadding: 4,
      },
      Drawer: {
        padding: 8
      },
      Input: {
        fontFamily: "Kanit, NotoSansThai, system-ui, sans-serif",
      },
      Select: {
        fontFamily: "Kanit, NotoSansThai, system-ui, sans-serif",
      },
    }
  };