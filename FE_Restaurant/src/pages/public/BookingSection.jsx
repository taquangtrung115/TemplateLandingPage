import React, { useRef, useState } from 'react';
import { ArrowUpRight, Check, Copy } from 'lucide-react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { Field, Notice } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useRequestId } from '../../hooks/useRequestId.js';
import { vi } from '../../i18n/vi.js';
import { clockTime, dateTime, localDate, minuteLabel, timeSlots } from '../../models/restaurant.js';
import { newTrackingKey, readSession, writeSession } from '../../utils/workspace.js';

function BookingStatus({ reservation }) {
  return <div className="reservation-result">
    <strong>{reservation.code}</strong>
    <span>{dateTime(reservation.startsAtUtc)} – {clockTime(reservation.endsAtUtc)} · {reservation.guests} {vi.public.seats}</span>
    <span className="reservation-status" role="status">{vi.status[reservation.status]}</span>
  </div>;
}

function TrackReservation() {
  const [key, setKey] = useState(() => readSession('last-booking'));
  const [reservation, setReservation] = useState(null);
  const action = useAction();

  function submit(event) {
    event.preventDefault();
    setReservation(null);
    void action.run(async () => {
      const match = key.trim().match(/^(BN-[0-9a-f]{12})\.([0-9a-f]{64})$/i);
      if (!match) throw new Error(vi.booking.invalidKey);
      setReservation(await restaurantApi.track({ code: match[1], trackingKey: match[2] }));
    });
  }

  return <form id="tra-cuu" className="tracking-form" onSubmit={submit}>
    <h3>{vi.nav.track}</h3>
    <p>{vi.booking.trackHint}</p>
    <Field label={vi.booking.key}>
      <input value={key} onChange={event => setKey(event.target.value)} maxLength={80} autoComplete="off" spellCheck="false" required />
    </Field>
    <button className="button button-secondary" type="submit" disabled={action.pending}>
      {action.pending ? vi.common.waiting : vi.booking.trackAction}
    </button>
    <Notice error={action.error} />
    {reservation && <BookingStatus reservation={reservation} />}
  </form>;
}

export default function BookingSection({ profile, maxGuests }) {
  const [date, setDate] = useState(localDate);
  const [slot, setSlot] = useState('');
  const [result, setResult] = useState(null);
  const [copied, setCopied] = useState(false);
  const [storedKey, setStoredKey] = useState(() => readSession('last-booking'));
  const trackingKey = useRef('');
  const requestIdFor = useRequestId();
  const action = useAction();
  const slots = profile ? timeSlots(profile, date) : [];
  const canBook = Boolean(profile && maxGuests);

  function submit(event) {
    event.preventDefault();
    if (!canBook || !slots.includes(Number(slot)) || !slot) return;
    const form = new FormData(event.currentTarget);
    const input = { date, startMinute: Number(slot), guests: Number(form.get('guests')),
      name: form.get('name'), phone: form.get('phone'), note: form.get('note') };
    void action.run(async () => {
      if (!trackingKey.current) trackingKey.current = newTrackingKey();
      const response = await restaurantApi.reserve({ ...input, requestId: requestIdFor(input), trackingKey: trackingKey.current });
      const key = response.code + '.' + trackingKey.current;
      writeSession('last-booking', key);
      setStoredKey(key);
      setResult({ reservation: response, key });
    });
  }

  function reset() {
    trackingKey.current = '';
    setResult(null);
    setCopied(false);
    setSlot('');
    action.clear();
  }

  return <section className="booking-section" id="dat-ban">
    <div className="site-container booking-layout">
      <div className="booking-intro">
        <h2>{vi.booking.title}</h2>
        <p>{vi.booking.intro}</p>
        <TrackReservation key={storedKey} />
      </div>
      {result ? <div className="booking-form booking-success">
        <h3><Check size={24} /> {vi.booking.received}</h3>
        <BookingStatus reservation={result.reservation} />
        <Field label={vi.booking.key} wide><input readOnly value={result.key} onFocus={event => event.target.select()} /></Field>
        <div className="form-actions">
          <button className="button" type="button" onClick={() => {
            navigator.clipboard?.writeText(result.key).then(() => setCopied(true)).catch(() => {});
          }}><Copy size={16} /> {copied ? vi.booking.copied : vi.booking.copy}</button>
          <button className="button button-secondary" type="button" onClick={reset}>{vi.booking.another}</button>
        </div>
      </div> : <form className="booking-form" onSubmit={submit}>
        <fieldset className="form-grid" disabled={!canBook || action.pending}>
          <Field label={vi.booking.name}><input name="name" autoComplete="name" maxLength={100} required /></Field>
          <Field label={vi.booking.phone}><input name="phone" type="tel" inputMode="tel" autoComplete="tel" maxLength={20} required /></Field>
          <Field label={vi.booking.date}><input type="date" value={date} min={localDate()} max={localDate(60)}
            onChange={event => { setDate(event.target.value); setSlot(''); }} required /></Field>
          <Field label={vi.booking.slot}><select value={slot} onChange={event => setSlot(event.target.value)} required>
            <option value="">{vi.booking.selectSlot}</option>
            {slots.map(minute => <option key={minute} value={minute}>{minuteLabel(minute)}</option>)}
          </select></Field>
          <Field label={vi.booking.guests}><input name="guests" type="number" min="1" max={maxGuests || 1}
            defaultValue={Math.min(maxGuests || 2, 2)} required /></Field>
          <Field label={vi.booking.note} wide><textarea name="note" maxLength={400} rows={3} /></Field>
        </fieldset>
        {canBook && !slots.length && <Notice>{vi.booking.noSlots}</Notice>}
        <Notice error={action.error} />
        <button className="button" type="submit" disabled={!canBook || !slots.length || action.pending}>
          {action.pending ? vi.common.waiting : vi.booking.send} <ArrowUpRight size={18} />
        </button>
      </form>}
    </div>
  </section>;
}
