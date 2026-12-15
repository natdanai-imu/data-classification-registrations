'use client';
import { LoadingOutlined } from '@ant-design/icons';
import { Spin } from 'antd';
import React from 'react';

type Props = {};

// biome-ignore lint/correctness/noEmptyPattern: <explanation>
export default function PageLoading({ }: Props) {
  return (
    <div className="flex flex-col items-center justify-center" style={{ height: 'calc(100vh - 260px' }}>
      <Spin indicator={<LoadingOutlined style={{ fontSize: 24 }} spin />} />
    </div>
  );
}
