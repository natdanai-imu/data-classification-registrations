import utils from "@/utils";
import { Grid } from "antd";
const { useBreakpoint } = Grid;

export const formLayout: any = {
  labelCol: {
    xs: { span: 24 },
    sm: { span: 12 },
    md: { span: 8 },
    lg: { span: 8 },
  },
  wrapperCol: {
    xs: { span: 24 },
    sm: { span: 12 },
    md: { span: 16 },
    lg: { span: 16 },
  },
};

export const getFormConfig = (): any => {
  // eslint-disable-next-line react-hooks/rules-of-hooks
  const isMobile = !utils.getBreakPoint(useBreakpoint()).includes("lg");
  return {
    layout: isMobile ? "vertical" : "horizontal",
    labelCol: {
      xs: { span: 24 },
      sm: { span: 24 },
      md: { span: 18 },
      lg: { span: 6 },
    },
  };
};

export const getKYCFormConfig = (): any => {
  return {
    layout: "vertical",
    labelCol: {
      xs: { span: 24 },
      sm: { span: 24 },
      md: { span: 24 },
      lg: { span: 24 },
    },
  };
};
