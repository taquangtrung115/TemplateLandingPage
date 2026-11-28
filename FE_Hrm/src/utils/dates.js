const locale = 'vi-VN';
export const timeZone = 'Asia/Ho_Chi_Minh';
const dateFormatter = new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' });
const hourFormatter = new Intl.DateTimeFormat(locale, { timeZone, hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
const numberFormatter = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
const dayFormatter = new Intl.DateTimeFormat(locale, { timeZone: 'UTC', weekday: 'short' });
export const vietnamDate = instant => dateFormatter.format(instant ?? new Date());
export const localClock = instant => hourFormatter.format(new Date(instant));
export const number = value => numberFormatter.format(value ?? 0);
export const money = value => number(value) + ' ₫';
export const clockText = time => time?.slice(0, 5) || '—';
export const toLocalTime = input => new Date(input + '+07:00').toISOString();

export function displayDate(value) {
  if (!value) return '—';
  const [year, month, day] = value.slice(0, 10).split('-');
  return [day, month, year].join('/');
}

export function dateFromParts(value) {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day, 12));
}

export function stepDate(value, mode, amount) {
  const date = dateFromParts(value);
  if (mode === 'month' || mode === 'year') {
    date.setUTCDate(1);
    date.setUTCMonth(date.getUTCMonth() + amount * (mode === 'year' ? 12 : 1));
  } else date.setUTCDate(date.getUTCDate() + amount * (mode === 'week' ? 7 : 1));
  return date.toISOString().slice(0, 10);
}

export function dateRange(start, end) {
  const dates = [];
  for (let day = start; day <= end; day = stepDate(day, 'day', 1)) dates.push(day);
  return dates;
}

export const weekday = value => dayFormatter.format(dateFromParts(value));
export const isWeekend = value => [0, 6].includes(dateFromParts(value).getUTCDay());
export const timeMinutes = value => { const [hour, minute] = value.split(':').map(Number); return hour * 60 + minute; };
