/** Payload ที่ถูก encode อยู่ใน JWT */
export interface IAuth2TokenPayload {
  sub: string;
  iss: string;
  aud: string;
  exp: number;
  iat: number;
  username: string;
  name: string;
  email: string;
  role: string;
  noEmail?: boolean;
  departmentCode?: string;
  unique_name?: string;
}

/** ข้อมูล User ที่เราเก็บใน localStorage + state */
export interface IAuth2User {
  accessToken: string;
  refreshToken: string;
  expiresAt: number;
  profile: IAuth2TokenPayload;
}

/** Request body สำหรับ login */
export interface IAuth2LoginRequest {
  username: string;
  password: string;
}

/** Request body สำหรับ reset-password ด้วย token */
export interface IAuth2ResetPasswordRequest {
  token: string;
  newPassword: string;
}

/** Request body สำหรับ change-password */
export interface IAuth2ChangePasswordRequest {
  oldPassword: string;
  newPassword: string;
}

/** Response จาก POST /api/auth2/login */
export interface IAuth2LoginResponse {
  access_token: string;
  refresh_token: string;
  expires_in: number;
  token_type: string;
  user: IAuth2TokenPayload;
}

/** Response จาก POST /api/auth2/refresh */
export interface IAuth2RefreshResponse {
  access_token: string;
  refresh_token?: string;
  expires_in: number;
  token_type: string;
}

/** Context type ที่ Provider จะ expose ให้ใช้ */
export interface IAuth2ContextType {
  user: IAuth2TokenPayload | undefined;
  username: string | undefined;
  role: string | undefined;
  token: string | undefined;
  isAuthenticated: boolean;
  login: (credentials: IAuth2LoginRequest) => Promise<void>;
  logout: () => Promise<void>;
}
