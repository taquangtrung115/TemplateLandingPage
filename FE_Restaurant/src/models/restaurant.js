export const currency = value => new Intl.NumberFormat('vi-VN', {
  style: 'currency', currency: 'VND', maximumFractionDigits: 0,
}).format(value);

export const quantityText = value => new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 }).format(value);

export function localDate(offset = 0, now = new Date()) {
  return new Date(now.getTime() + (7 + offset * 24) * 3600000).toISOString().slice(0, 10);
}

export function minuteLabel(minute) {
  return String(Math.floor(minute / 60)).padStart(2, '0') + ':' + String(minute % 60).padStart(2, '0');
}

export function timeSlots(profile, date, now = new Date()) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(date)) return [];
  const result = [];
  for (let minute = profile.opensAtMinute; minute + profile.bookingMinutes <= profile.closesAtMinute; minute += 30) {
    const start = new Date(date + 'T' + minuteLabel(minute) + ':00+07:00');
    if (start > now) result.push(minute);
  }
  return result;
}

export const dateTime = value => new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh', dateStyle: 'short', timeStyle: 'short',
}).format(new Date(value));

export const clockTime = value => new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh', timeStyle: 'short',
}).format(new Date(value));

export const reservationActions = {
  Pending: ['Confirmed', 'Rejected', 'Cancelled'],
  Confirmed: ['Confirmed', 'Seated', 'NoShow', 'Cancelled'],
  Seated: ['Completed'],
};
