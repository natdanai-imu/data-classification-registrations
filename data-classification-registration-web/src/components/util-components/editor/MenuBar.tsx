"use client";

import { Editor } from "@tiptap/react";
import { Button, Space, Divider, Dropdown, MenuProps, Tooltip } from "antd";
import {
  BoldOutlined,
  ItalicOutlined,
  StrikethroughOutlined,
  OrderedListOutlined,
  UnorderedListOutlined,
  CodeOutlined,
  ArrowLeftOutlined,
  ArrowRightOutlined,
  LineOutlined,
  FormatPainterOutlined,
  UndoOutlined, RedoOutlined, UnderlineOutlined,
  LinkOutlined, AlignLeftOutlined, AlignCenterOutlined,
  AlignRightOutlined, MenuUnfoldOutlined, FileImageOutlined,
  DownOutlined
} from "@ant-design/icons";

import {

} from "@ant-design/icons";

interface Props {
  editor: Editor | null;
}

const MenuBar = ({ editor, disabled }: { editor: Editor | null, disabled?: boolean }) => {
  if (!editor) return null;

  // เมนูสำหรับปุ่ม H (Headings)
  // const headingItems: MenuProps['items'] = [
  //   { key: '1', label: 'Heading 1', onClick: () => editor.chain().focus().toggleNode('heading', 'heading', { level: 1 }).run() },
  //   { key: '2', label: 'Heading 2', onClick: () => editor.chain().focus().toggleNode('heading', 'heading', { level: 2 }).run() },
  //   { key: '3', label: 'Heading 3', onClick: () => editor.chain().focus().toggleNode('heading', 'heading', { level: 3 }).run() },
  // ];

  return (
    <div style={{ padding: "8px", borderBottom: "1px solid #f0f0f0", display: 'flex', flexWrap: 'wrap', gap: '4px', opacity: disabled ? 0.5 : 1, pointerEvents: disabled ? "none" : "auto" }}>
      {/* <Space size={2}>
        <Dropdown menu={{ items: headingItems }}>
          <Button type="text">H <DownOutlined style={{ fontSize: '10px' }} /></Button>
        </Dropdown> 
        <Button type="text" icon={<UnorderedListOutlined />} onClick={() => editor.chain().focus().toggleNode("bulletList", "listItem").run()} disabled={disabled} />
        <Button type="text" icon={<OrderedListOutlined />} onClick={() => editor.chain().focus().toggleNode("orderedList", "listItem").run()} disabled={disabled} />
        <Button type="text" icon={<MenuUnfoldOutlined />} disabled={disabled} />
      </Space> */}
      {/* <Divider orientation="vertical" style={{ height: '24px' }} /> */}
      <Space size={2}>
        <Button type={editor.isActive("bold") ? "primary" : "text"} icon={<BoldOutlined />} onClick={() => editor.chain().focus().toggleMark("bold").run()} disabled={disabled} />
        <Button type={editor.isActive("italic") ? "primary" : "text"} icon={<ItalicOutlined />} onClick={() => editor.chain().focus().toggleMark("italic").run()} disabled={disabled} />
        <Button type={editor.isActive("strike") ? "primary" : "text"} icon={<StrikethroughOutlined />} onClick={() => editor.chain().focus().toggleMark("strike").run()} disabled={disabled} />
        {/* <Button type={editor.isActive("code") ? "primary" : "text"} icon={<CodeOutlined />} onClick={() => editor.chain().focus().toggleMark("code").run()} /> */}
        <Button type={editor.isActive("underline") ? "primary" : "text"} icon={<UnderlineOutlined />} onClick={() => editor.chain().focus().toggleMark("underline").run()} disabled={disabled} />
        {/* <Button type="text" icon={<LinkOutlined />} onClick={() => {
          const url = window.prompt('URL');
          if (url) editor.chain().focus().setLink({ href: url }).run();
        }} /> */}
      </Space>
      {/* <Divider orientation="vertical" style={{ height: '24px' }} />
      <Space size={2}>
        <Button size="small" type={editor.isActive("superscript") ? "primary" : "text"} onClick={() => editor.chain().focus().toggleMark("superscript").run()} disabled={disabled}>x²</Button>
        <Button size="small" type={editor.isActive("subscript") ? "primary" : "text"} onClick={() => editor.chain().focus().toggleMark("subscript").run()} disabled={disabled}>x₂</Button>
      </Space> */}
      <Divider orientation="vertical" style={{ height: '24px' }} />
      <Space size={2}>
        <Button type="text" icon={<AlignLeftOutlined />} onClick={() => editor.chain().focus().setTextAlign('left').run()} disabled={disabled} />
        <Button type="text" icon={<AlignCenterOutlined />} onClick={() => editor.chain().focus().setTextAlign('center').run()} disabled={disabled} />
        <Button type="text" icon={<AlignRightOutlined />} onClick={() => editor.chain().focus().setTextAlign('right').run()} disabled={disabled} />
      </Space>
      {/* <Button type="text" icon={<FileImageOutlined />} onClick={() => {
        const url = window.prompt('Image URL');
        if (url) editor.chain().focus().setImage({ src: url }).run();
      }}> Add</Button> */}
    </div>
  );
};

export default MenuBar;