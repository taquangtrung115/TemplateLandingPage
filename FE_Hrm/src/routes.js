import { LayoutDashboard, UsersRound, BriefcaseBusiness, ClipboardCheck, FileText, CalendarRange, Clock3, Hourglass, CarFront, Wallet, Gift, ShieldCheck, Settings2, MapPin, ListChecks } from 'lucide-react';

export const paths = {
  login: '/login', careers: '/careers', me: '/me', checkIn: '/me/check-in', schedule: '/me/schedule', requests: '/me/requests',
  payslips: '/me/payslips', assessment: '/me/appraisals', admin: '/admin', employees: '/admin/employees', recruitment: '/admin/recruitment',
  appraisals: '/admin/appraisals', contracts: '/admin/contracts', timeline: '/admin/timeline', attendance: '/admin/attendance',
  leaves: '/admin/leaves-overtime', trips: '/admin/trips-vehicles', payroll: '/admin/payroll', welfare: '/admin/welfare',
  insurance: '/admin/insurance', catalogs: '/admin/catalogs',
};

export const adminNavigation = [
  { title: 'Điều hành', items: [
    [paths.admin, 'Tổng quan nhân sự', LayoutDashboard], [paths.employees, 'Hồ sơ & Tổ chức', UsersRound],
    [paths.recruitment, 'Tuyển dụng', BriefcaseBusiness], [paths.appraisals, 'Đánh giá nhân sự', ClipboardCheck],
    [paths.contracts, 'Hợp đồng', FileText],
  ] },
  { title: 'Ca làm & Chấm công', items: [
    [paths.timeline, 'Timeline phân ca', CalendarRange], [paths.attendance, 'Chấm công & Kỳ công', Clock3],
    [paths.leaves, 'Phép & Tăng ca', Hourglass], [paths.trips, 'Công tác & Điều xe', CarFront],
  ] },
  { title: 'Lương & Chế độ', items: [
    [paths.payroll, 'Tính lương & Kỳ lương', Wallet], [paths.welfare, 'Phúc lợi & Hiếu hỉ', Gift],
    [paths.insurance, 'Bảo hiểm', ShieldCheck], [paths.catalogs, 'Danh mục', Settings2],
  ] },
];

export const selfNavigation = [{ title: 'Cổng nhân viên', items: [
  [paths.me, 'Tổng quan cá nhân', LayoutDashboard], [paths.checkIn, 'Chấm công GPS', MapPin],
  [paths.schedule, 'Lịch làm & Bảng công', CalendarRange], [paths.requests, 'Đơn của tôi', ListChecks],
  [paths.payslips, 'Phiếu lương & BHXH', Wallet], [paths.assessment, 'Tự đánh giá', ClipboardCheck],
] }];
