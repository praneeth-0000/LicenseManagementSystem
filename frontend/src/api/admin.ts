import { api } from './client';

export type DashboardData = {
  totalCustomers: number;
  activeSubscriptions: number;
  pendingRequests: number;
  totalRevenue: number;
  recentActivities: Array<{ type: string; customer: string; pack: string; timestamp: string }>;
};

export type Customer = { id: number; name: string; email: string; phone?: string; createdAt: string; updatedAt: string };
export type SubscriptionPack = { id: number; name: string; description?: string; sku: string; price: number; validityMonths: number; createdAt: string; updatedAt: string };
export type Subscription = {
  id: number; customerId: number; packId: number; status: string;
  packName: string; packSku: string; price: number; validityMonths: number;
  requestedAt?: string; approvedAt?: string; assignedAt?: string; expiresAt?: string; deactivatedAt?: string;
  createdAt: string; updatedAt: string;
};

export function getDashboard(token: string) {
  return api.get<{ success: boolean; data: DashboardData }>('/api/v1/admin/dashboard', token);
}

export function listCustomers(token: string, page = 1, limit = 10, search?: string) {
  const q = new URLSearchParams({ page: String(page), limit: String(limit) });
  if (search) q.set('search', search);
  return api.get<{ success: boolean; customers: Customer[]; pagination: { page: number; limit: number; total: number } }>(
    `/api/v1/admin/customers?${q}`,
    token
  );
}

export function createCustomer(token: string, data: { name: string; email: string; phone: string }) {
  return api.post<{ success: boolean; customer: Customer }>('/api/v1/admin/customers', data, token);
}

export function getCustomer(token: string, id: number) {
  return api.get<{ success: boolean; customer: Customer }>(`/api/v1/admin/customers/${id}`, token);
}

export function updateCustomer(token: string, id: number, data: { name?: string; phone?: string }) {
  return api.put<{ success: boolean; customer: Customer }>(`/api/v1/admin/customers/${id}`, data, token);
}

export function deleteCustomer(token: string, id: number) {
  return api.delete<{ success: boolean; message: string }>(`/api/v1/admin/customers/${id}`, token);
}

export function listPacks(token: string, page = 1, limit = 10) {
  const q = new URLSearchParams({ page: String(page), limit: String(limit) });
  return api.get<{ success: boolean; packs: SubscriptionPack[]; pagination: { page: number; limit: number; total: number } }>(
    `/api/v1/admin/subscription-packs?${q}`,
    token
  );
}

export function createPack(token: string, data: { name: string; description: string; sku: string; price: number; validityMonths: number }) {
  return api.post<{ success: boolean; pack: SubscriptionPack }>('/api/v1/admin/subscription-packs', data, token);
}

export function updatePack(token: string, id: number, data: Partial<{ name: string; description: string; sku: string; price: number; validityMonths: number }>) {
  return api.put<{ success: boolean; pack: SubscriptionPack }>(`/api/v1/admin/subscription-packs/${id}`, data, token);
}

export function deletePack(token: string, id: number) {
  return api.delete<{ success: boolean; message: string }>(`/api/v1/admin/subscription-packs/${id}`, token);
}

export function listSubscriptions(token: string, page = 1, limit = 10, status?: string) {
  const q = new URLSearchParams({ page: String(page), limit: String(limit) });
  if (status) q.set('status', status);
  return api.get<{ success: boolean; subscriptions: Subscription[]; pagination: { page: number; limit: number; total: number } }>(
    `/api/v1/admin/subscriptions?${q}`,
    token
  );
}

export function approveSubscription(token: string, subscriptionId: number) {
  return api.post<{ success: boolean; message: string }>(`/api/v1/admin/subscriptions/${subscriptionId}/approve`, undefined, token);
}

export function rejectSubscription(token: string, subscriptionId: number) {
  return api.post<{ success: boolean; message: string }>(`/api/v1/admin/subscriptions/${subscriptionId}/reject`, undefined, token);
}

export function assignSubscription(token: string, customerId: number, packId: number) {
  return api.post<{ success: boolean; message: string }>(`/api/v1/admin/customers/${customerId}/assign-subscription`, { packId }, token);
}

export function unassignSubscription(token: string, customerId: number, subscriptionId: number) {
  return api.delete<{ success: boolean; message: string }>(`/api/v1/admin/customers/${customerId}/subscription/${subscriptionId}`, token);
}
