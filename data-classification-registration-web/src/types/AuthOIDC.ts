export interface IOIDCUser {
  id_token: string;
  session_state: string;
  access_token: string;
  refresh_token: string;
  token_type: string;
  scope: string;
  profile: IProfile;
  expires_at: number;
}

export interface IProfile {
  iss: string;
  iat: number;
  exp: number;
  aud: string;
  sid: string;
  sub: string;
  idp: string;
  application_name: string;
  application_role: string;
  application_role_permissions: string[];
  "AspNet.Identity.SecurityStamp": string;
  branch_code: string;
  email: string;
  email_verified: boolean;
  employee_code: string;
  mobile_phone: string;
  name: string;
  name_th: string;
  name_en: string;
  permission: string[];
  phone_number: string;
  position_code: string;
  position_name: string;
  preferred_username: string;
  role: string[];
  image: string | undefined;
  department_name_th: string;
  department_name_en: string;
}
