"use client";
import Image from "next/image";
import React, { useState } from "react";
import { Button } from "antd";
import { WindowsFilled } from "@ant-design/icons";
import { useAuth } from "react-oidc-context";
import { env } from "next-runtime-env";

export default function LogInAAA() {
    const auth = useAuth();
    const [loading, setLoading] = useState(false);

    const msgError =
        typeof window !== "undefined"
            ? localStorage.getItem(`msgError`)
            : null;

    const handleSignin = () => {
        setLoading(true);
        localStorage.removeItem("msgError");
        console.log("login:")
        auth.signinRedirect().then(() => { console.log("login signinRedirect") }).catch((e: any) => {
            console.log("error login:", e)
        });
    };

    return (
        <div className="h-screen">
            <div
                className="flex min-h-full  flex-1 flex-col justify-center"
                style={{ backgroundColor: "#fff" }}
            >
                <div
                    className="sm:mx-auto sm:w-full sm:max-w-sm"
                    style={{ borderRadius: 10, minWidth: 800, marginTop: -100 }}
                >
                    <div className="">
                        <div className="text-center mt-4">
                            <h3 className="text-[45px] mb-5 mt-3">
                                <div className="textgrandhome">{env("NEXT_PUBLIC_APPNAME")}</div>
                            </h3>
                        </div>
                        <div className="pr-14 text-right" style={{ marginTop: -5, marginRight: '10%' }}>
                            <span className=" text-gray-500 text-[12px]">
                                VERSION:
                                {env("NEXT_PUBLIC_ENVNAME") !== "prod" ? (
                                    <span className="text-blue-700 ml-2">
                                        [ {env("NEXT_PUBLIC_ENVNAME")} ]
                                    </span>
                                ) : (
                                    <span></span>
                                )}
                                &nbsp;  {env("NEXT_PUBLIC_APPVERSION")}
                            </span>
                        </div>
                        <div
                            className="flex-initial text-right"
                            style={{ marginTop: -140, marginRight: '15%' }}
                        >
                            <Image
                                src={env("NEXT_PUBLIC_LOGOBANK") ?? ""}
                                alt="Landscape picture"
                                width={180}
                                height={50}
                                quality={100}
                                className="ml-auto"
                            />
                        </div>
                        <div className=" text-center p-4" style={{ marginTop: 120 }}>
                            <Button
                                icon={<WindowsFilled />}
                                type="primary"
                                onClick={() => handleSignin()}
                                loading={loading}
                            >
                                Sign In with Employee Account
                            </Button>
                        </div>
                        {!!msgError && (
                            <div className={"mt-3 text-red-500 text-center"}>
                                {msgError}
                            </div>
                        )}
                    </div>
                </div>
                <div className="mt-10 sm:mx-auto sm:w-full sm:max-w-sm"></div>
            </div>
        </div>
    );
}
