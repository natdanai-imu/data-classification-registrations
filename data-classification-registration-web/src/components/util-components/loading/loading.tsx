"use client"
import { Card, Skeleton, Spin } from "antd";
import React from "react";
import { LoadingOutlined } from "@ant-design/icons";

type Props = {};

// biome-ignore lint/correctness/noEmptyPattern: <explanation>
export default function ComponentLoading({ }: Props) {
  return (
    <div
      className="flex flex-col items-center justify-center"
      style={{ height: 200 }}
    >
      <Card style={{ width: "100%" }} >
        <Skeleton active paragraph={{ rows: 3 }} />
      </Card>
      {/*<Spin indicator={<LoadingOutlined style={{ fontSize: 24 }} spin />} />*/}
    </div>
  );
}
