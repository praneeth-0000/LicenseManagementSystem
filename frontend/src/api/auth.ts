import { api } from './client';

export async function adminLogin(email: string, password: string) {
  return api.post<{ success: boolean; token: string; email: string; expiresIn: number }>(
    '/api/admin/login',
    { email, password }
  );
}

export async function customerLogin(email: string, password: string) {
  return api.post<{ success: boolean; token: string; name: string; phone?: string; expiresIn: number }>(
    '/api/customer/login',
    { email, password }
  );
}

export async function customerSignup(name: string, email: string, password: string, phone: string) {
  return api.post<{ success: boolean; token: string; name: string; phone?: string; expiresIn: number }>(
    '/api/customer/signup',
    { name, email, password, phone }
  );
}
