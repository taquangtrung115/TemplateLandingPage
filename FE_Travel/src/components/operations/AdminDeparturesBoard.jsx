import { useCallback, useState } from 'react';
import { travelApi } from '../../api/travel-api.js';
import { useResource } from '../../hooks/use-resource.js';
import { dateTime, statusText } from '../../utils/presentation.js';
import { QueueState } from './QueueState.jsx';

const attentionLabels = {
  TourUnpublished: 'Tour đã ẩn',
  GuideUnavailable: 'Thiếu hướng dẫn viên đủ điều kiện',
  NoConfirmedGuests: 'Còn dưới 48 giờ và chưa có khách xác nhận',
  PendingHolds: 'Còn dưới 24 giờ và còn chỗ đang giữ',
};

function Manifest({ id, onClose }) {
  const load = useCallback(signal => travelApi.manifest(id, signal), [id]);
  const manifest = useResource(load, id);
  return <section className="surface form-stack">
    <div className="inline-actions"><h2>Danh sách đoàn đã xác nhận</h2><button type="button" className="subtle" onClick={onClose}>Đóng</button></div>
    <QueueState state={manifest} />
    {manifest.data && <>
      <p><strong>{manifest.data.title}</strong> · {dateTime(manifest.data.startsAtUtc, manifest.data.timeZone)}</p>
      <p>Điểm tập trung · {manifest.data.meetingPoint}</p>
      {manifest.data.groups.length === 0 ? <p className="muted">Chưa có đoàn đã xác nhận.</p> :
        <ul className="guide-calendar">{manifest.data.groups.map(group => <li key={group.code}>
          <div><strong>{group.name}</strong><p>{group.code} · {group.guests} khách</p></div>
          <div><span>{group.phone}</span><p className="muted">{group.guideName || 'Chưa có hướng dẫn viên'}</p></div>
        </li>)}</ul>}
    </>}
  </section>;
}

export default function AdminDeparturesBoard() {
  const [days, setDays] = useState(7);
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const [manifestId, setManifestId] = useState(null);
  const load = useCallback(signal => travelApi.readiness(days, page, signal), [days, page]);
  const board = useResource(load, [days, page, revision].join(':'));

  function choosePage(next) {
    setManifestId(null);
    setPage(next);
  }

  return <div className="section-flow">
    <div className="surface form-grid">
      <label>Khoảng theo dõi<select value={days} onChange={event => { setDays(Number(event.target.value)); choosePage(1); }}>
        <option value={3}>3 ngày tới</option><option value={7}>7 ngày tới</option>
        <option value={14}>14 ngày tới</option><option value={30}>30 ngày tới</option>
      </select></label>
      <button type="button" className="subtle" onClick={() => setRevision(value => value + 1)}>Cập nhật</button>
    </div>
    <QueueState state={board} />
    {manifestId && <Manifest key={manifestId} id={manifestId} onClose={() => setManifestId(null)} />}
    {board.data?.items.length === 0 && <p className="notice">Chưa có chuyến mở trong khoảng đã chọn.</p>}
    {board.data?.items.map(trip => <article className="surface form-stack" key={trip.id}>
      <div><h2>{trip.title}</h2><p className="muted">{statusText[trip.mode]} · {dateTime(trip.startsAtUtc, trip.timeZone)} · {trip.timeZone}</p></div>
      <p>{trip.confirmedGuests} khách xác nhận · {trip.heldGuests} chỗ đang giữ · {trip.capacity} chỗ tối đa</p>
      {trip.mode === 'Group' && <p>Hướng dẫn viên · {trip.guideName || 'Chưa phân công'}</p>}
      {trip.attention.length > 0 && <ul className="notice">{trip.attention.map(flag => <li key={flag}>{attentionLabels[flag]}</li>)}</ul>}
      <button type="button" className="subtle" onClick={() => setManifestId(trip.id)}>Mở danh sách đoàn</button>
    </article>)}
    {(page > 1 || board.data?.hasMore) && <div className="inline-actions">
      <button type="button" className="subtle" disabled={page === 1} onClick={() => choosePage(page - 1)}>Trang trước</button>
      <span>Trang {page}</span>
      <button type="button" className="subtle" disabled={!board.data?.hasMore} onClick={() => choosePage(page + 1)}>Trang sau</button>
    </div>}
  </div>;
}
