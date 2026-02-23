import { api } from './client';

export type CustomerSubscription = {
  id: number;
  pack: { name: string; sku: string; price: number; validityMonths: number };
  status: string;
  assignedAt?: string;
  expiresAt?: string;
  isValid: boolean;
};

export type SubscriptionHistoryItem = {
  id: number;
  packName: string;
  status: string;
  assignedAt?: string;
  expiresAt?: string;
};

export function getCurrentSubscription(token: string) {
  return api.get<{ success: boolean; subscription: CustomerSubscription | null }>('/api/v1/customer/subscription', token);
}

export function requestSubscription(token: string, sku: string) {
  return api.post<{ success: boolean; message: string; subscription: { id: number; status: string; requestedAt: string } }>(
    '/api/v1/customer/subscription',
    { sku },
    token
  );
}

export function deactivateSubscription(token: string) {
  return api.delete<{ success: boolean; message: string; deactivatedAt: string }>('/api/v1/customer/subscription', token);
}

export function reactivateSubscription(token: string) {
  return api.post<{ success: boolean; message: string }>('/api/v1/customer/subscription/reactivate', undefined, token);
}

export type SubscriptionPack = {
  id: number;
  name: string;
  description?: string;
  sku: string;
  price: number;
  validityMonths: number;
};

export function listPacks(token: string, page = 1, limit = 50) {
  const q = new URLSearchParams({ page: String(page), limit: String(limit) });
  return api.get<{ success: boolean; packs: SubscriptionPack[]; pagination: { page: number; limit: number; total: number } }>(
    `/api/v1/customer/subscription-packs?${q}`,
    token
  );
}

export function getSubscriptionHistory(token: string, page = 1, limit = 10, sort = 'desc') {
  const q = new URLSearchParams({ page: String(page), limit: String(limit), sort });
  return api.get<{
    success: boolean;
    history: SubscriptionHistoryItem[];
    pagination: { page: number; limit: number; total: number };
  }>(`/api/v1/customer/subscription-history?${q}`, token);
}
