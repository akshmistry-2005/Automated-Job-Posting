export interface CurrentUser {
  userId: number;
  email: string;
  fullName: string;
  tenantId: number;
  tenantSlug: string;
  companyName: string;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export interface ChangePasswordPayload {
  currentPassword: string;
  newPassword: string;
}
