import { useState } from 'react';
import { travelApi } from '../../api/travel-api.js';
import { useQueue, useSave } from '../../hooks/use-operations.js';
import { dateTime, money, providerLabel, statusText } from '../../utils/presentation.js';
import Timeline from '../Timeline.jsx';
import { QueuePager, QueueState } from './QueueState.jsx';

export default function AdminQueue({ section }) {
  const rows = useQueue(section);
  const [selected, setSelected] = useState(null);
  const form = useSave(() => { setSelected(null); rows.refresh(); });

  function handleSave(event) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    const data = section === 'tickets' ? { status: fields.get('status'), reply: fields.get('reply') }
      : { note: fields.get('note'), isRefunded: fields.has('isRefunded') };
    form.save(() => travelApi.save(section, selected.id, data));
  }

  return <div className="section-flow">
    {selected && <section className="surface form-stack">
      <h2>{selected.details?.code || selected.code}</h2>
      {form.error && <p className="notice" role="alert">{form.error}</p>}
      {section === 'bookings' && <>
        <p>{selected.name} · {selected.email} · {selected.phone}</p>
        <p>{selected.details.timeline.title} · {selected.details.timeline.guide} · {selected.details.guests} khách</p>
        <p>{dateTime(selected.details.timeline.startsAtUtc, selected.details.timeline.timeZone)} · {money(selected.details.amount)}</p>
        <Timeline stops={selected.details.timeline.itinerary} />
        <button className="subtle" onClick={() => setSelected(null)}>Đóng</button>
      </>}
      {section !== 'bookings' && <form className="form-stack" onSubmit={handleSave}>
        {section === 'tickets' ? <>
          <p>{selected.name} · {selected.email}{selected.bookingCode && ' · ' + selected.bookingCode}</p>
          <p className="message">{selected.message}</p>
          <label>Trạng thái<select name="status" defaultValue={selected.status}><option value="Open">Mới</option>
            <option value="InProgress">Đang xử lý</option><option value="Closed">Đã đóng</option></select></label>
          <label>Phản hồi<textarea name="reply" rows="4" maxLength="3000" defaultValue={selected.reply ?? ''} /></label>
        </> : <>
          <p>{providerLabel[selected.provider]} · Tham chiếu {selected.reference || selected.orderNumber}</p>
          <p>Dự kiến {money(selected.expectedAmount)} · Đã nhận {money(selected.receivedAmount || 0)}</p>
          <label>Ghi chú đối soát<textarea name="note" maxLength="1500" defaultValue={selected.reviewNote ?? ''} required /></label>
          <label className="check"><input type="checkbox" name="isRefunded" /> Đã hoàn tiền ngoài hệ thống</label>
        </>}
        <div className="inline-actions"><button className="action" disabled={form.busy}>Lưu</button>
          <button className="subtle" type="button" disabled={form.busy} onClick={() => setSelected(null)}>Đóng</button></div>
      </form>}
    </section>}
    <QueueState state={rows} />
    {rows.data?.length > 0 && <div className="table-wrap"><table>
      <thead><tr><th>Mã</th><th>Thông tin</th><th>Trạng thái</th><th><span className="visually-hidden">Thao tác</span></th></tr></thead>
      <tbody>{rows.data.map(row => <tr key={row.id}>
        <td><strong>{row.details?.code || row.code}</strong></td>
        <td>{row.details ? row.details.timeline.title + ' · ' + row.name : row.provider ? providerLabel[row.provider] + ' · ' + money(row.expectedAmount) : row.name}</td>
        <td><span className="status" data-status={row.details?.status || row.status}>{statusText[row.details?.status || row.status]}</span></td>
        <td>{(section !== 'payments' || row.status === 'NeedsReview' || row.status === 'Pending' && row.receivedAmount > 0) &&
          <button className="subtle" onClick={() => { form.clear(); setSelected(row); }}>{section === 'payments' ? 'Đối soát' : 'Mở'}</button>}</td>
      </tr>)}</tbody>
    </table></div>}
    <QueuePager state={rows} />
  </div>;
}
