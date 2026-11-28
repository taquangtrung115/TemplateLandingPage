import { useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { ExternalLink, Mail, Phone } from 'lucide-react';
import { travelApi } from '../api/travel-api.js';
import { newGuestToken, readSession, writeSession } from '../utils/workspace.js';
import { statusText } from '../utils/presentation.js';

export default function Support({ settings }) {
  const [params] = useSearchParams();
  const bookingCode = params.get('booking') || '';
  const bookingToken = readSession('booking', bookingCode);
  const [ticket, setTicket] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const pending = useRef(false);
  const intent = useRef(null);

  async function handleSubmit(event, isTracking) {
    event.preventDefault();
    if (pending.current) return;
    const form = event.currentTarget;
    const fields = Object.fromEntries(new FormData(form));
    pending.current = true;
    setBusy(true);
    setError('');
    try {
      if (isTracking) {
        const token = fields.token.trim().toLowerCase();
        const result = await travelApi.trackTicket({ code: fields.code.trim().toUpperCase(), token });
        setTicket({ ...result, token });
      } else {
        const key = JSON.stringify(fields);
        if (intent.current?.key !== key) intent.current = { key, token: newGuestToken() };
        const { token } = intent.current;
        const booking = bookingToken ? { code: bookingCode, token: bookingToken } : null;
        const result = await travelApi.ticket({ ...fields, token, booking });
        writeSession('ticket', result.code, token);
        setTicket({ ...result, token, message: fields.message });
        intent.current = null;
        form.reset();
      }
    } catch (failure) { setError(failure.message); }
    finally { setBusy(false); pending.current = false; }
  }

  const info = settings.data;
  return <section className="shell standard-page">
    <p className="eyebrow">Liên hệ hãng tour</p><h1>Hỗ trợ chuyến đi</h1>
    {settings.error && <p className="notice" role="alert">{settings.error}</p>}
    {info && <div className="contact-links">
      {info.zaloUrl && <Contact href={info.zaloUrl} title="Zalo OA" />}
      {info.facebookUrl && <Contact href={info.facebookUrl} title="Facebook Page" />}
      {info.messengerUrl && <Contact href={info.messengerUrl} title="Messenger" />}
      {info.phone && <a className="subtle" href={'tel:' + info.phone.replace(/[^+0-9]/g, '')}><Phone size={16} aria-hidden="true" /> {info.phone}</a>}
      {info.email && <a className="subtle" href={'mailto:' + encodeURIComponent(info.email).replace('%40', '@')}><Mail size={16} aria-hidden="true" /> {info.email}</a>}
      {info.hours && <p>{info.hours}</p>}
    </div>}
    {error && <p className="notice" role="alert">{error}</p>}
    <div className="support-layout">
      <form className="surface form-stack" onSubmit={event => handleSubmit(event, false)}>
        <h2>Gửi yêu cầu</h2>{bookingToken && <p>Booking <strong>{bookingCode}</strong></p>}
        <label>Họ tên<input name="name" maxLength="100" autoComplete="name" required /></label>
        <label>Email<input name="email" maxLength="254" type="email" autoComplete="email" required /></label>
        <label>Nội dung<textarea name="message" rows="5" maxLength="3000" required /></label>
        <button className="action" disabled={busy} type="submit">Gửi hỗ trợ</button>
      </form>
      <div className="section-flow">
        <form className="surface form-stack" onSubmit={event => handleSubmit(event, true)}>
          <h2>Tra cứu yêu cầu</h2>
          <label>Mã yêu cầu<input name="code" maxLength="32" required /></label>
          <label>Mã tra cứu bí mật<input name="token" pattern="[A-Fa-f0-9]{64}" autoComplete="off" required /></label>
          <button className="subtle" disabled={busy} type="submit">Tra cứu</button>
        </form>
        {ticket && <section className="surface form-stack"><h2>{ticket.code}</h2>
          <p className="status" data-status={ticket.status}>{statusText[ticket.status]}</p>
          <p>{ticket.message}</p>{ticket.reply && <p><strong>Phản hồi</strong><br />{ticket.reply}</p>}
          <details><summary>Mã tra cứu bí mật</summary><code className="access-code">{ticket.token}</code></details>
        </section>}
      </div>
    </div>
  </section>;
}

function Contact({ href, title }) {
  return <a className="subtle" href={href} target="_blank" rel="noopener noreferrer">{title} <ExternalLink size={16} aria-hidden="true" /></a>;
}
