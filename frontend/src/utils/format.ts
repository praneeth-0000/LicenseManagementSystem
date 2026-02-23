/**
 * Format amount in Indian Rupees (INR).
 * Uses en-IN locale for Indian number grouping (lakhs, crores).
 */
export function formatINR(amount: number): string {
  return new Intl.NumberFormat('en-IN', {
    style: 'currency',
    currency: 'INR',
    maximumFractionDigits: 2,
    minimumFractionDigits: 0,
  }).format(amount);
}

/**
 * Format date/time for Indian locale (DD/MM/YYYY, 12-hour with AM/PM).
 */
export function formatDateTime(date: string | Date | undefined | null): string {
  if (date == null) return '–';
  const d = typeof date === 'string' ? new Date(date) : date;
  return new Intl.DateTimeFormat('en-IN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: true,
  }).format(d);
}

/**
 * Format date only (DD/MM/YYYY).
 */
export function formatDate(date: string | Date | undefined | null): string {
  if (date == null) return '–';
  const d = typeof date === 'string' ? new Date(date) : date;
  return new Intl.DateTimeFormat('en-IN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(d);
}
