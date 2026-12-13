import { workspaceApiBase } from './tenantScope';

const currency = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 });
const date = new Intl.DateTimeFormat('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh', dateStyle: 'short', timeStyle: 'short' });
export const money = value => currency.format(value ?? 0);
export const at = value => value ? date.format(new Date(value)) : '—';
export const assetBase = '/assets/virtualfit/';
export function imageUrl(value) {
  if (/^\/virtualfit-image\/[a-f0-9-]{36}$/i.test(value || '')) return workspaceApiBase() + '/images/' + value.split('/').at(-1);
  return /^(https:\/\/|\/assets\/virtualfit\/)/.test(value || '') ? value : '';
}

export const orderStates = {
  Pending: 'Chờ xác nhận', Confirmed: 'Đã xác nhận', Packing: 'Đang đóng gói',
  Shipping: 'Đang giao', Delivered: 'Đã giao', Cancelled: 'Đã hủy',
};
export const paymentStates = {
  Unpaid: 'Chưa thanh toán', PendingVerify: 'Chờ đối soát', Paid: 'Đã thanh toán', Failed: 'Thanh toán lỗi', RefundPending: 'Chờ hoàn tiền', Refunded: 'Đã hoàn tiền',
  Verified: 'Đã đối soát', Rejected: 'Đã từ chối',
};
export const billStates = { Issued: 'Đã phát hành', Voided: 'Đã hủy', Draft: 'Bản nháp' };
export const receiptStates = { Completed: 'Đã nhập', Cancelled: 'Đã hủy', Draft: 'Bản nháp' };
export const methods = { MoMo: 'Ví MoMo', BankVietQr: 'Chuyển khoản VietQR', Cod: 'Thanh toán khi nhận hàng' };
export const deliveries = {
  StandardShipping: { label: 'Giao tiêu chuẩn', fee: 25000, carriers: ['GHN', 'GHTK'] },
  ExpressSameDay: { label: 'Hỏa tốc trong ngày', fee: 45000, carriers: ['Express2H'] },
  StorePickup: { label: 'Nhận tại showroom', fee: 0, carriers: ['StorePickup'] },
};
