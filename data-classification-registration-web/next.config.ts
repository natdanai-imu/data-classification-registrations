/** @type {import('next').NextConfig} */

const BASE_PROXY = process.env.BASE_PROXY ?? "http://172.17.57.182";
const apikey = process.env.API_KEY;
const nextConfig = {
  productionBrowserSourceMaps: false,
  logging: {
    fetches: {
      fullUrl: true,
    },
  },
  compiler: {
    styledComponents: true,
  },
  reactStrictMode: false,
  images: {
    unoptimized: true,
    remotePatterns: [
      {
        protocol: 'https',
        hostname: 'cdn.npd.tcbank.local',
        pathname: '/images/**',
      },
      {
        protocol: 'https',
        hostname: 'cdn.prd.tcbank.local',
        pathname: '/images/**',
      },
    ],
  },
  env: {
    LOGOBANK: process.env.NEXT_PUBLIC_LOGOBANK,
    envname: process.env.NEXT_PUBLIC_ENVNAME,
    appversion: process.env.NEXT_PUBLIC_APPVERSION,
  },
  // webpack: (config:any) => {
  //   config.externals = [...config.externals, "canvas", "jsdom"];
  //   return config;
  // },
  async headers() {
    return [
      {
        source: "/(.*?)",
        headers: [
          {
            key: "Strict-Transport-Security",
            value: "max-age=31536000; includeSubDomains",
          },
          { key: "Access-Control-Allow-Credentials", value: "true" },
          { key: "Access-Control-Allow-Origin", value: "*" },
          {
            key: "Access-Control-Allow-Methods",
            value: "GET,OPTIONS,PATCH,DELETE,POST,PUT",
          },
          {
            key: "Access-Control-Allow-Headers",
            value:
              "X-CSRF-Token, X-Requested-With, Accept, Accept-Version, Content-Length, Content-MD5, Content-Type, Date, X-Api-Version",
          },
        ],
      },
    ];
  },
  // async rewrites() {
  //   if (BASE_PROXY) {
  //     return [
  //       {
  //         source: "/api/:path*",
  //         destination: `${BASE_PROXY}/api/:path*`,
  //       },
  //     ];
  //   } else {
  //     return [];
  //   }
  // },
};

module.exports = nextConfig;
