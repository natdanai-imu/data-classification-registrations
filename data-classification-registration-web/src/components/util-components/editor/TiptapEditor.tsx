"use client";

import { useEditor, EditorContent } from "@tiptap/react";
import BubbleMenuExtension from "@tiptap/extension-bubble-menu";
import StarterKit from "@tiptap/starter-kit";
import { useEffect, useState, useCallback } from "react";
import MenuBar from "./MenuBar";
import { Card, Input, Button, Space, Divider } from "antd";
import Underline from '@tiptap/extension-underline'
import Superscript from '@tiptap/extension-superscript'
import Subscript from '@tiptap/extension-subscript'
import TextAlign from '@tiptap/extension-text-align'
import Link from '@tiptap/extension-link'
import Image from '@tiptap/extension-image'
import dynamic from "next/dynamic";

import {
    CheckOutlined, ExportOutlined, DeleteOutlined
} from "@ant-design/icons";

interface TiptapEditorProps {
    value?: string;
    onChange?: (content: string) => void;
    disabled?: boolean;
}

const TiptapEditor = ({ value, onChange, disabled }: TiptapEditorProps) => {
    const editor = useEditor({
        extensions: [
            StarterKit,
            Underline,
            Superscript,
            Subscript,
            Link.configure({
                openOnClick: disabled,
                HTMLAttributes: {
                    class: "editor-link", // กำหนดคลาสเพื่อใส่สีม่วงตามรูป
                    target: "_blank",
                    rel: "noopener noreferrer",
                },
            }),
            BubbleMenuExtension,
            // Image,
            TextAlign.configure({ types: ['heading', 'paragraph'] }),
        ],
        editorProps: {
            attributes: {
                class: 'min-h-[200px] cursor-text p-4 focus:outline-none',
            },
        },
        immediatelyRender: false,
        content: value || "",
        editable: !disabled,
        onUpdate: ({ editor }) => onChange?.(editor.getHTML()),

    });

    // Sync ค่าจากภายนอกเข้าสู่ Editor (เช่น กรณี Reset Form)
    useEffect(() => {
        if (editor && value !== editor.getHTML()) {
            editor.commands.setContent(value || "");
        }
    }, [value, editor]);

    useEffect(() => {
        console.log("disabled", disabled)
        if (editor && !editor.isDestroyed) {
            // สั่งปิด/เปิดการพิมพ์โดยตรงไปที่ instance ของ Tiptap
            editor.setEditable(!disabled);
            console.log("editor.setEditable(!disabled);")
        }
    }, [disabled, editor]);

    return (
        <Card
            styles={{ body: { padding: 0 } }}
            className={`editor-container ${disabled ? "editor-disabled" : ""}`}
            style={{
                border: "1px solid #d9d9d9",
                borderRadius: "8px",
                backgroundColor: disabled ? "#f5f5f5" : "#fff", // พื้นหลังเทาแบบ antd
                cursor: disabled ? "not-allowed" : "text",
                transition: "all 0.3s"
            }}
        >
            {!disabled && (
                <MenuBar editor={editor} disabled={disabled} />
            )}
            <EditorContent editor={editor} />

            <style jsx global>{`
            .tiptap-inner-content {
                padding: 16px;
                min-height: 1000px;
                outline: none;
            }
            /* ซ่อน scrollbar สำหรับ toolbar กรณีล้น */
            .tiptap-toolbar::-webkit-scrollbar {
                display: none;
                }
            /* ทำให้เนื้อหาข้างในดูจางลง */
            .editor-disabled .tiptap {
            color: rgba(0, 0, 0, 0.25);
            pointer-events: none;
            }
            /* ปิดการเลือกข้อความเมื่อ disabled */
            .editor-disabled .tiptap * {
            pointer-events: ${disabled ? "none" : "auto"};
            }

            /* แต่เปิดให้ <a> คลิกได้ */
            .editor-disabled .tiptap a {
            pointer-events: auto;
            cursor: pointer;
            }
`}</style>
        </Card>
    );
};

export default TiptapEditor;