const currency = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 });
export const money = value => currency.format(value);
export const dateTime = (date, timeZone = undefined) => new Intl.DateTimeFormat('vi-VN', {
  dateStyle: 'medium', timeStyle: 'short', timeZone,
}).format(new Date(date));

export function itineraryDate(start, timeZone, day) {
  const parts = new Intl.DateTimeFormat('en', { year: 'numeric', month: 'numeric', day: 'numeric', timeZone })
    .formatToParts(new Date(start));
  const values = Object.fromEntries(parts.filter(part => part.type !== 'literal').map(part => [part.type, Number(part.value)]));
  return new Intl.DateTimeFormat('vi-VN', { dateStyle: 'medium', timeZone: 'UTC' })
    .format(new Date(Date.UTC(values.year, values.month - 1, values.day + day - 1)));
}

export function timelineDays(stops) {
  const days = new Map();
  for (const stop of stops) {
    if (!days.has(stop.day)) days.set(stop.day, []);
    days.get(stop.day).push(stop);
  }
  return [...days].sort(([left], [right]) => left - right).map(([day, items]) =>
    [day, [...items].sort((left, right) => left.time.localeCompare(right.time))]);
}

export function localInput(date) {
  if (!date) return '';
  const instant = new Date(date);
  return new Date(instant.getTime() - instant.getTimezoneOffset() * 60_000).toISOString().slice(0, 16);
}

export const statusText = {
  Held: 'Đang giữ chỗ', Confirmed: 'Đã xác nhận', Expired: 'Đã hết hạn', Cancelled: 'Đã hủy',
  Pending: 'Chờ thanh toán', Paid: 'Đã nhận đủ', NeedsReview: 'Cần đối soát', Refunded: 'Đã ghi nhận hoàn tiền',
  Open: 'Mới', InProgress: 'Đang xử lý', Closed: 'Đã đóng', Group: 'Tour ghép', Private: 'Tour riêng', Unavailable: 'Lịch nghỉ',
};

export const providerLabel = { momo: 'MoMo', payos: 'Chuyển khoản VietQR' };
