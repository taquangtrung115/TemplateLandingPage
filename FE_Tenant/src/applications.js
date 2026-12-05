import { Aperture, Compass, FileText, PanelsTopLeft, Shirt, UsersRound, Utensils } from 'lucide-react';

export const applications = [
  { key: 'quoting', name: 'Quoting', icon: FileText, description: 'Sản phẩm, khách hàng và báo giá.' },
  { key: 'landing', name: 'Landing Page', icon: PanelsTopLeft, description: 'Thiết kế và xuất bản landing page.' },
  { key: 'photoprint', name: 'Photo Print', icon: Aperture, description: 'Sản phẩm ảnh, đơn in và hỗ trợ khách hàng.' },
  { key: 'virtualfit', name: 'VirtualFit', icon: Shirt, description: 'Thử đồ 3D, bán thời trang, nhập hàng và hóa đơn.' },
  { key: 'restaurant', name: 'Nhà hàng', icon: Utensils, description: 'Nhận đặt bàn, thực đơn, bán món và quản lý kho.' },
  { key: 'travel', name: 'Travel', icon: Compass, description: 'Tour, lịch hướng dẫn viên, booking và thanh toán.' },
  { key: 'hrm', name: 'HRM & Payroll', icon: UsersRound, description: 'Nhân sự, ca làm việc, chấm công GPS, lương và bảo hiểm.' },
  { key: 'reelmark', name: 'Reelmark', icon: PanelsTopLeft, description: 'Danh mục công khai từ Quoting và yêu cầu liên hệ TVS.' },
];

export const getApplicationName = key => applications.find(item => item.key === key)?.name ?? key;

export function getPortalAppUrl(tenantKey, appKey, userPage = false) {
  const local = new URL(window.location.origin);
  local.port = '5176';
  const configured = import.meta.env.VITE_PORTAL_ORIGIN || (import.meta.env.DEV ? local.origin : 'https://oneportal-workspace.vercel.app');
  try {
    const url = new URL(configured);
    if (url.origin !== configured || !['https:', 'http:'].includes(url.protocol)) return null;
    const workspace = '/t/' + encodeURIComponent(tenantKey) + '/' + encodeURIComponent(appKey);
    return new URL(workspace + (userPage ? '?open=user' : '/admin'), url).href;
  } catch { return null; }
}
