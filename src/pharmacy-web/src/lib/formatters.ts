export type UserRole = 'Admin' | 'WarehouseManager' | 'Pharmacist';
export type DocumentStatus = 'Draft' | 'Completed' | 'Cancelled';
export type BatchStatus = 'Active' | 'Depleted' | 'Expired' | 'Disposed';
export type PrescriptionStatus = 'Pending' | 'Fulfilled' | 'Expired' | 'Cancelled';
export type CustomerTier = 'Standard' | 'Silver' | 'Gold' | 'VIP';
export type PaymentMethod = 'Cash' | 'BankTransfer' | 'Card';
export type PromotionDiscountType = 'Percentage' | 'FixedAmount';
export type ReturnExchangeType = 'Return' | 'Exchange';

export function formatVnd(value: number | null | undefined): string {
  const num = Number(value ?? 0);
  return `${Math.round(num).toLocaleString('vi-VN')} đ`;
}

export function formatNumber(value: number | null | undefined): string {
  const num = Number(value ?? 0);
  return num.toLocaleString('vi-VN');
}

export function formatDate(value: string | Date | null | undefined): string {
  if (!value) return '—';
  const d = typeof value === 'string' ? new Date(value) : value;
  if (Number.isNaN(d.getTime())) return '—';
  const day = String(d.getDate()).padStart(2, '0');
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const year = d.getFullYear();
  return `${day}/${month}/${year}`;
}

export function formatDateTime(value: string | Date | null | undefined): string {
  if (!value) return '—';
  const d = typeof value === 'string' ? new Date(value) : value;
  if (Number.isNaN(d.getTime())) return '—';
  const hh = String(d.getHours()).padStart(2, '0');
  const mm = String(d.getMinutes()).padStart(2, '0');
  return `${formatDate(d)} ${hh}:${mm}`;
}

export function toIsoDateInput(date: Date = new Date()): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

export function addDays(date: Date, days: number): Date {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

export function translateRole(role?: UserRole | null): string {
  switch (role) {
    case 'Admin':
      return 'Quản trị viên (Admin)';
    case 'WarehouseManager':
      return 'Thủ kho GPP';
    case 'Pharmacist':
      return 'Dược sĩ bán hàng';
    default:
      return 'Chưa xác thực';
  }
}

export function translateDocumentStatus(status: DocumentStatus): string {
  switch (status) {
    case 'Draft':
      return 'Nháp';
    case 'Completed':
      return 'Hoàn tất';
    case 'Cancelled':
      return 'Đã hủy';
  }
}

export function translateBatchStatus(status: BatchStatus): string {
  switch (status) {
    case 'Active':
      return 'Đang lưu hành';
    case 'Depleted':
      return 'Hết tồn';
    case 'Expired':
      return 'Hết hạn';
    case 'Disposed':
      return 'Đã xuất hủy';
  }
}

export function translatePrescriptionStatus(status: PrescriptionStatus): string {
  switch (status) {
    case 'Pending':
      return 'Chờ cấp thuốc';
    case 'Fulfilled':
      return 'Đã cấp đơn';
    case 'Expired':
      return 'Quá hạn';
    case 'Cancelled':
      return 'Đã hủy';
  }
}

export function translatePaymentMethod(method: PaymentMethod): string {
  switch (method) {
    case 'Cash':
      return 'Tiền mặt';
    case 'BankTransfer':
      return 'Chuyển khoản';
    case 'Card':
      return 'Thẻ POS';
  }
}
