import { useCallback, useRef, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { ArrowLeft, CalendarDays, MapPin, UsersRound } from 'lucide-react';
import { travelApi } from '../api/travel-api.js';
import { useResource } from '../hooks/use-resource.js';
import Timeline from '../components/Timeline.jsx';
import { bookingPath, paths } from '../routes/paths.js';
import { dateTime, money, statusText } from '../utils/presentation.js';
import { fingerprint, newGuestToken, readSession, writeSession } from '../utils/workspace.js';

export default function Tour() {
  const { slug } = useParams();
  const [params] = useSearchParams();
  const read = useCallback(signal => travelApi.tour(slug, signal), [slug]);
  const tour = useResource(read, slug);
  return <div className="shell standard-page">
    <Link className="text-link back" to={paths.tours}><ArrowLeft size={16} aria-hidden="true" /> Khám phá tour</Link>
    {tour.loading && <p role="status">Đang tải lịch trình…</p>}
    {tour.error && <p className="notice" role="alert">{tour.error}</p>}
    {tour.data && <TourDetails key={slug} tour={tour.data} params={params} />}
  </div>;
}

function TourDetails({ tour, params }) {
  return <>
    <div className="detail-heading"><div><p className="eyebrow">{tour.destination} · {statusText[tour.mode]} · {tour.days} ngày</p>
      <h1>{tour.title}</h1><p>{tour.summary}</p></div>
      {tour.imageUrl && <img src={tour.imageUrl} alt={tour.destination} />}
    </div>
    <div className="detail-layout">
      <section className="section-flow">
        <div className="brief"><MapPin size={19} aria-hidden="true" /><div><strong>Điểm hẹn</strong><p>{tour.meetingPoint}</p></div></div>
        <h2>Lịch trình chuyến đi</h2>
        <p className="muted">Giờ địa phương · {tour.timeZone}</p>
        <Timeline stops={tour.itinerary} />
        <h2>Chi phí bao gồm</h2><p>{tour.included || 'Liên hệ hãng tour để biết chi tiết.'}</p>
        <h2>Điều kiện đặt tour</h2><p>{tour.policy}</p>
      </section>
      <DeparturePicker tour={tour} params={params} />
    </div>
  </>;
}

function DeparturePicker({ tour, params }) {
  const initialDeparture = tour.departures.find(item => item.seats > 0 &&
    (!params.get('from') || item.localDate >= params.get('from')) && (!params.get('to') || item.localDate <= params.get('to')));
  const [departureId, setDepartureId] = useState(initialDeparture?.id || '');
  const [guests, setGuests] = useState(Math.min(50, Math.max(1, Number(params.get('guests')) || 1)));
  const [selectedGuide, setSelectedGuide] = useState('');
  const [error, setError] = useState('');
  const [version, setVersion] = useState(0);
  const [saving, setSaving] = useState(false);
  const pending = useRef(false);
  const navigate = useNavigate();
  const load = useCallback(signal => travelApi.availability(departureId, Number(guests), signal), [departureId, guests]);
  const availability = useResource(load, departureId && Number(guests) >= 1 && Number(guests) <= 50
    ? [departureId, guests, version].join(':') : null);
  const slots = availability.data;
  const guideId = tour.mode === 'Group' ? slots?.guides[0]?.id : selectedGuide;
  const canBook = Boolean(guideId && slots?.guides.some(guide => guide.id === guideId) && slots.seats >= Number(guests));
  const departure = tour.departures.find(item => item.id === departureId);

  async function handleHold(event) {
    event.preventDefault();
    if (!canBook || pending.current) return;
    const fields = Object.fromEntries(new FormData(event.currentTarget));
    const details = { departureId, guideId, guests: Number(guests),
      quotedAmount: slots.amount, name: fields.name, email: fields.email, phone: fields.phone, acceptedPolicy: fields.policy === 'on' };
    const intent = [details.departureId, details.guideId, details.guests, details.quotedAmount].join(':');
    const storageSlot = 'hold-intent';
    pending.current = true;
    setSaving(true);
    setError('');
    try {
      const requestKey = await fingerprint(JSON.stringify(details));
      const prior = readSession(storageSlot, intent);
      const separator = prior.indexOf(':');
      const token = separator > 0 && prior.slice(separator + 1) === requestKey ? prior.slice(0, separator) : newGuestToken();
      writeSession(storageSlot, intent, token + ':' + requestKey);
      const booking = await travelApi.hold({ ...details, token });
      writeSession('booking', booking.code, token);
      writeSession(storageSlot, intent, '');
      navigate(bookingPath(booking.code));
    } catch (failure) {
      setError(failure.message);
      if (failure.status === 409) {
        writeSession(storageSlot, intent, '');
        setSelectedGuide('');
        setVersion(value => value + 1);
      }
    } finally {
      pending.current = false;
      setSaving(false);
    }
  }

  return <section className="booking-panel">
    <h2>Chọn chuyến</h2><p className="quote"><strong>{money(tour.price)}</strong> / khách</p>
    {!tour.departures.length ? <p>Hãng tour chưa mở lịch. <Link to={paths.support}>Liên hệ hỗ trợ</Link>.</p> :
      <form className="form-stack" onSubmit={handleHold}>
        <label><span><CalendarDays size={16} aria-hidden="true" /> Ngày khởi hành</span>
          <select required value={departureId} onChange={event => { setDepartureId(event.target.value); setSelectedGuide(''); }}>
            <option value="">Chọn ngày</option>
            {tour.departures.map(item => <option key={item.id} value={item.id} disabled={item.seats === 0}>
              {dateTime(item.startsAtUtc, tour.timeZone)} · {item.seats ? item.seats + ' chỗ' : 'Đã kín'}</option>)}
          </select>
        </label>
        <label><span><UsersRound size={16} aria-hidden="true" /> Số khách</span>
          <input required type="number" min="1" max="50" value={guests} onChange={event => { setGuests(event.target.value); setSelectedGuide(''); }} /></label>
        {departure && <p className="muted">Kết thúc {dateTime(departure.endsAtUtc, tour.timeZone)}</p>}
        {availability.loading && <p role="status">Đang kiểm tra chỗ và lịch hướng dẫn viên…</p>}
        {availability.error && <p className="notice" role="alert">{availability.error}</p>}
        {slots && (slots.guides.length === 0 ? <p className="notice">Không đủ chỗ hoặc hướng dẫn viên. Hãy thử chuyến khác.</p> :
          <fieldset className="guide-options"><legend>{tour.mode === 'Group' ? 'Hướng dẫn viên phụ trách' : 'Chọn hướng dẫn viên'}</legend>
            {slots.guides.map(guide => <label key={guide.id} className="guide-option">
              {tour.mode === 'Private' && <input type="radio" name="guide" value={guide.id} checked={guideId === guide.id}
                onChange={() => setSelectedGuide(guide.id)} required />}
              <span><strong>{guide.name}</strong><small>{guide.languages}</small>{guide.bio && <small>{guide.bio}</small>}</span>
            </label>)}
          </fieldset>)}
        {canBook && <>
          <details><summary>Xem lại lịch trình trước khi giữ chỗ</summary>
            <Timeline stops={tour.itinerary} start={departure.startsAtUtc} timeZone={tour.timeZone} />
          </details>
          <label>Họ tên<input name="name" maxLength="100" required autoComplete="name" /></label>
          <label>Email<input name="email" type="email" maxLength="254" required autoComplete="email" /></label>
          <label>Số điện thoại<input name="phone" type="tel" maxLength="32" required autoComplete="tel" /></label>
          <label className="check"><input type="checkbox" name="policy" required /> Tôi đồng ý điều kiện đặt tour.</label>
          <dl className="total"><dt>Tổng tiền</dt><dd>{money(slots.amount)}</dd></dl>
        </>}
        {error && <p className="notice" role="alert">{error}</p>}
        <button className="action" type="submit" disabled={!canBook || saving}>{saving ? 'Đang giữ chỗ…' : 'Giữ chỗ và thanh toán'}</button>
      </form>}
  </section>;
}
