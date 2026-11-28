import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { CalendarDays, Check, Clock3, Copy, MapPin } from 'lucide-react';
import { travelApi } from '../api/travel-api.js';
import Timeline from '../components/Timeline.jsx';
import { paths, withQuery } from '../routes/paths.js';
import { dateTime, money, providerLabel, statusText } from '../utils/presentation.js';
import { readSession, writeSession } from '../utils/workspace.js';

export default function Booking() {
  const [params] = useSearchParams();
  const code = params.get('code') || '';
  return <BookingTracker key={code} initialCode={code} />;
}

function BookingTracker({ initialCode }) {
  const storedToken = readSession('booking', initialCode);
  const [access, setAccess] = useState(storedToken ? { code: initialCode, token: storedToken } : null);
  const [record, setRecord] = useState(null);
  const [failure, setFailure] = useState('');
  const [copied, setCopied] = useState(false);
  const [busy, setBusy] = useState(false);
  const [requestVersion, setRequestVersion] = useState(0);
  const [seconds, setSeconds] = useState(0);
  const pending = useRef(false);

  const load = useCallback(async signal => {
    if (!access) return;
    try {
      const result = await travelApi.booking(access, signal);
      if (signal.aborted) return;
      writeSession('booking', access.code, access.token);
      setRecord(result);
      setFailure('');
    } catch (error) {
      if (!signal.aborted) setFailure(error.message);
    }
  }, [access]);

  useEffect(() => {
    if (!access) return;
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
  }, [access, load, requestVersion]);

  const booking = record?.booking;
  useEffect(() => {
    if (booking?.status !== 'Held') return;
    const deadline = new Date(booking.expiresAtUtc).getTime();
    function tick() {
      const remaining = Math.max(0, Math.ceil((deadline - Date.now()) / 1000));
      setSeconds(remaining);
    }
    tick();
    const interval = window.setInterval(tick, 1000);
    return () => window.clearInterval(interval);
  }, [booking?.status, booking?.expiresAtUtc]);

  useEffect(() => {
    if (booking?.status !== 'Held' || !record?.payment) return;
    const controller = new AbortController();
    const interval = window.setInterval(() => load(controller.signal), 8000);
    return () => { window.clearInterval(interval); controller.abort(); };
  }, [booking?.status, record?.payment?.provider, load]);

  function handleTrack(event) {
    event.preventDefault();
    const values = Object.fromEntries(new FormData(event.currentTarget));
    setRecord(null);
    setFailure('');
    setAccess({ code: values.code.trim().toUpperCase(), token: values.token.trim().toLowerCase() });
  }

  async function handleAction(operation) {
    if (!access || pending.current) return;
    pending.current = true;
    setBusy(true);
    setFailure('');
    try { await operation(); }
    catch (error) { setFailure(error.message); }
    finally { pending.current = false; setBusy(false); }
  }

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(booking.code + '\n' + access.token);
      setCopied(true);
    } catch { setCopied(false); }
  }

  const paymentLocked = record?.payment && (record.payment.isLocked ?? true);

  return <section className="shell standard-page">
    <p className="eyebrow">Chuyến đi của bạn</p><h1>{booking ? booking.timeline.title : 'Tra cứu đặt tour'}</h1>
    {failure && <p className="notice" role="alert">{failure}</p>}
    {!booking && <form className="form-stack surface narrow" onSubmit={handleTrack}>
      <label>Mã đặt tour<input name="code" defaultValue={initialCode} maxLength="32" required /></label>
      <label>Mã tra cứu bí mật<input name="token" autoComplete="off" pattern="[A-Fa-f0-9]{64}" required /></label>
      <button className="action" type="submit">Tra cứu</button>
      {access && !failure && <p role="status">Đang kiểm tra booking…</p>}
    </form>}
    {booking && <div className="detail-layout">
      <div className="section-flow">
        <p className="status" data-status={booking.status}>{booking.status === 'Confirmed' && <Check size={16} aria-hidden="true" />} {statusText[booking.status]}</p>
        <div className="brief"><CalendarDays size={18} aria-hidden="true" /><div><strong>Lịch khởi hành</strong>
          <p>{dateTime(booking.timeline.startsAtUtc, booking.timeline.timeZone)} – {dateTime(booking.timeline.endsAtUtc, booking.timeline.timeZone)}</p></div></div>
        <div className="brief"><MapPin size={18} aria-hidden="true" /><div><strong>{booking.timeline.meetingPoint}</strong>
          <p>Hướng dẫn viên {booking.timeline.guide} · {booking.guests} khách</p></div></div>
        <h2>Lịch trình đã giữ</h2><Timeline stops={booking.timeline.itinerary} start={booking.timeline.startsAtUtc} timeZone={booking.timeline.timeZone} />
        <h2>Điều kiện đặt tour</h2><p>{booking.timeline.policy}</p>
      </div>
      <aside className="booking-panel form-stack">
        <h2>Thông tin đặt tour</h2>
        <p>Mã đặt tour <strong>{booking.code}</strong></p>
        <details><summary>Mã tra cứu bí mật</summary>
          <p className="muted">Lưu hai mã này để tra cứu trên thiết bị khác.</p>
          <code className="access-code">{access.token}</code>
          <button className="subtle" onClick={handleCopy}><Copy size={16} aria-hidden="true" /> {copied ? 'Đã sao chép' : 'Sao chép hai mã'}</button>
        </details>
        <dl className="total"><dt>Tổng thanh toán</dt><dd>{money(booking.amount)}</dd></dl>
        {record.payment && <p>Thanh toán <strong>{statusText[record.payment.status]}</strong></p>}
        {booking.status === 'Held' && seconds > 0 && <>
          <p className="brief"><Clock3 size={17} aria-hidden="true" /> Hết hạn sau {Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')}</p>
          {record.providers.filter(provider => !paymentLocked || record.payment.provider === provider).map(provider =>
            <button className="action" disabled={busy} key={provider} onClick={() => handleAction(async () => {
              const result = await travelApi.pay({ access, provider });
              window.location.assign(result.checkoutUrl);
            })}>Thanh toán qua {providerLabel[provider]}</button>)}
          {!record.providers.length && <p className="notice">Chưa có phương thức thanh toán trực tuyến phù hợp với booking này.</p>}
          {!paymentLocked && <button className="subtle" disabled={busy} onClick={() => handleAction(async () => {
            await travelApi.cancel(access);
            setRequestVersion(value => value + 1);
          })}>Hủy giữ chỗ</button>}
        </>}
        {booking.status === 'Held' && seconds === 0 && <p className="muted">Đã tới giờ hết hạn. Cập nhật để xem trạng thái mới nhất.</p>}
        <button className="subtle" disabled={busy} onClick={() => setRequestVersion(value => value + 1)}>Cập nhật trạng thái</button>
        <Link className="text-link" to={withQuery(paths.support, { booking: booking.code })}>Hỗ trợ về booking</Link>
      </aside>
    </div>}
  </section>;
}
