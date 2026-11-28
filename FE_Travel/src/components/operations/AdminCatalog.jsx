import { useState } from 'react';
import { Plus, Trash2 } from 'lucide-react';
import { travelApi } from '../../api/travel-api.js';
import { useDirectory, useQueue, useSave } from '../../hooks/use-operations.js';
import { dateTime, localInput, money, statusText } from '../../utils/presentation.js';
import { QueuePager, QueueState } from './QueueState.jsx';

const sectionNames = { tours: 'tour', guides: 'hướng dẫn viên', departures: 'chuyến' };
const emptyStop = { day: 1, time: '09:00', title: '', description: '' };

export default function AdminCatalog({ section }) {
  const rows = useQueue(section);
  const [editing, setEditing] = useState(null);
  const form = useSave(() => { setEditing(null); rows.refresh(); });
  const tours = useDirectory('tours', editing !== null && section !== 'tours');
  const guides = useDirectory('guides', editing !== null && section === 'departures');

  function handleEdit(row) {
    form.clear();
    setEditing(row);
  }

  return <div className="section-flow">
    <div className="inline-actions"><button className="action" onClick={() => handleEdit({})}><Plus size={17} aria-hidden="true" /> Thêm {sectionNames[section]}</button></div>
    {editing && <section className="surface form-stack">
      <h2>{editing.id ? 'Cập nhật' : 'Thêm'} {sectionNames[section]}</h2>
      {(tours.error || guides.error || form.error) && <p className="notice" role="alert">{tours.error || guides.error || form.error}</p>}
      {(tours.loading || guides.loading) && <p role="status">Đang tải dữ liệu liên quan…</p>}
      {!tours.loading && !guides.loading && !tours.error && !guides.error && <CatalogForm key={editing.id || 'new'}
        section={section} row={editing} tours={tours.data || []} guides={guides.data || []} busy={form.busy}
        onClose={() => setEditing(null)} onSave={data => form.save(() => travelApi.save(section, editing.id, data))} />}
    </section>}
    <QueueState state={rows} />
    {rows.data?.length > 0 && <div className="table-wrap">
      <table><thead><tr><th>Tên</th><th>Chi tiết</th><th>Trạng thái</th><th><span className="visually-hidden">Thao tác</span></th></tr></thead>
        <tbody>{rows.data.map(row => <tr key={row.id}>
          <td><strong>{row.title || row.name}</strong></td>
          <td>{section === 'tours' ? statusText[row.mode] + ' · ' + money(row.price)
            : section === 'guides' ? row.languages : dateTime(row.startsAtUtc, row.timeZone) + ' · ' + row.capacity + ' chỗ'}</td>
          <td>{(row.isOpen ?? row.isActive ?? row.isPublished) ? 'Đang mở' : 'Đã ẩn'}</td>
          <td><button className="subtle" onClick={() => handleEdit(row)}>Sửa</button></td>
        </tr>)}</tbody>
      </table>
    </div>}
    <QueuePager state={rows} />
  </div>;
}

function CatalogForm({ section, row, tours, guides, busy, onClose, onSave }) {
  const [stops, setStops] = useState(() => (row.itinerary || [emptyStop]).map((stop, index) => ({ ...stop, key: index })));
  const [tourId, setTourId] = useState(row.tourId || '');
  const [nextStop, setNextStop] = useState(stops.length);
  const tour = tours.find(tour => tour.id === tourId);

  function handleSubmit(event) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    const data = Object.fromEntries(fields);
    if (section === 'tours') {
      data.isPublished = fields.has('isPublished');
      data.days = Number(data.days);
      data.price = Number(data.price);
      data.itinerary = stops.map(({ day, time, title, description }) => ({ day: Number(day), time, title, description }));
    } else if (section === 'guides') {
      data.isActive = fields.has('isActive');
      data.tourIds = fields.getAll('tourIds');
    } else {
      data.tourId = tourId;
      data.isOpen = fields.has('isOpen');
      data.guideId = data.guideId || null;
      data.capacity = Number(data.capacity);
      data.startsAt = new Date(data.startsAt).toISOString();
      data.endsAt = new Date(data.endsAt).toISOString();
    }
    onSave(data);
  }

  function changeStop(key, field, value) {
    setStops(items => items.map(stop => stop.key === key ? { ...stop, [field]: value } : stop));
  }
  return <form className="form-stack" onSubmit={handleSubmit}>
    {section === 'tours' && <>
      <div className="form-grid">
        <TextField name="title" label="Tên tour" row={row} max={160} />
        <TextField name="slug" label="Slug" row={row} max={100} pattern="[a-z0-9]+(?:-[a-z0-9]+)*" />
        <TextField name="destination" label="Điểm đến" row={row} max={120} />
        <TextField name="country" label="Mã quốc gia" row={row} defaultValue="VN" max={2} pattern="[A-Z]{2}" />
        <TextField name="timeZone" label="Múi giờ IANA" row={row} defaultValue="Asia/Ho_Chi_Minh" max={80} />
        <label>Loại tour<select name="mode" defaultValue={row.mode || 'Group'}><option value="Group">Tour ghép</option><option value="Private">Tour riêng</option></select></label>
        <label>Số ngày<input type="number" name="days" min="1" max="30" defaultValue={row.days || 1} required /></label>
        <label>Giá VND / khách<input type="number" name="price" min="1000" max="100000000" defaultValue={row.price || ''} required /></label>
        <TextField name="imageUrl" label="Đường dẫn ảnh" row={row} max={500} required={false} />
        <TextField name="meetingPoint" label="Điểm gặp" row={row} max={500} />
      </div>
      <label>Tóm tắt<textarea name="summary" defaultValue={row.summary} maxLength="1500" required /></label>
      <label>Bao gồm<textarea name="included" defaultValue={row.included} maxLength="2000" /></label>
      <label>Điều kiện đặt tour<textarea name="policy" defaultValue={row.policy} maxLength="2000" required /></label>
      <fieldset className="stop-editor"><legend>Lịch trình theo giờ địa phương</legend>
        {stops.map(stop => <div className="stop-row" key={stop.key}>
          <label>Ngày<input aria-label={'Ngày của hoạt động ' + (stops.indexOf(stop) + 1)} type="number" min="1" max="30" required value={stop.day}
            onChange={e => changeStop(stop.key, 'day', e.target.value)} /></label>
          <label>Giờ<input type="time" required value={stop.time} onChange={e => changeStop(stop.key, 'time', e.target.value)} /></label>
          <label>Hoạt động<input required value={stop.title} maxLength="200" onChange={e => changeStop(stop.key, 'title', e.target.value)} /></label>
          <label>Mô tả<input value={stop.description} maxLength="600" onChange={e => changeStop(stop.key, 'description', e.target.value)} /></label>
          <button className="subtle" type="button" aria-label="Xóa hoạt động" disabled={stops.length <= 1}
            onClick={() => setStops(items => items.filter(item => item.key !== stop.key))}><Trash2 size={17} aria-hidden="true" /></button>
        </div>)}
        <button className="subtle" type="button" disabled={stops.length >= 150} onClick={() => {
          setStops(items => [...items, { ...emptyStop, key: nextStop }]); setNextStop(key => key + 1);
        }}>Thêm hoạt động</button>
      </fieldset>
      <label className="check"><input type="checkbox" name="isPublished" defaultChecked={row.isPublished} /> Hiển thị trên trang bán tour</label>
    </>}
    {section === 'guides' && <>
      <TextField name="name" label="Tên hiển thị" row={row} max={100} />
      <TextField name="languages" label="Ngôn ngữ" row={row} max={150} />
      <label>Giới thiệu<textarea name="bio" defaultValue={row.bio} maxLength="1500" /></label>
      <fieldset className="qualification-list"><legend>Tour có thể hướng dẫn</legend>
        {tours.map(tour => <label className="check" key={tour.id}><input type="checkbox" name="tourIds" value={tour.id}
          defaultChecked={row.tourIds?.includes(tour.id)} /> {tour.title}</label>)}
      </fieldset>
      <label className="check"><input type="checkbox" name="isActive" defaultChecked={row.isActive ?? true} /> Đang nhận tour</label>
    </>}
    {section === 'departures' && <>
      <label>Tour<select value={tourId} disabled={Boolean(row.id)} onChange={event => setTourId(event.target.value)} required>
        <option value="">Chọn tour</option>{tours.map(tour => <option value={tour.id} key={tour.id}>{tour.title}</option>)}</select></label>
      <p className="muted">Ngày giờ nhập theo múi giờ của thiết bị ({Intl.DateTimeFormat().resolvedOptions().timeZone}).{tour && ' Múi giờ chuyến: ' + tour.timeZone + '.'}</p>
      <div className="form-grid">
        <label>Bắt đầu<input type="datetime-local" name="startsAt" defaultValue={localInput(row.startsAtUtc)} required /></label>
        <label>Kết thúc<input type="datetime-local" name="endsAt" defaultValue={localInput(row.endsAtUtc)} required /></label>
        <label>Sức chứa<input type="number" name="capacity" min="1" max="200" defaultValue={row.capacity || 8} required /></label>
        {tour?.mode === 'Group' && <label>Hướng dẫn viên<select key={tourId} name="guideId" defaultValue={row.guideId || ''}>
          <option value="">Chưa phân công</option>
          {guides.filter(guide => guide.isActive && guide.tourIds.includes(tourId)).map(guide => <option key={guide.id} value={guide.id}>{guide.name}</option>)}
        </select></label>}
      </div>
      <label className="check"><input type="checkbox" name="isOpen" defaultChecked={row.isOpen ?? true} /> Mở cho khách đặt</label>
    </>}
    <div className="inline-actions"><button type="submit" className="action" disabled={busy}>{busy ? 'Đang lưu…' : 'Lưu'}</button>
      <button type="button" className="subtle" disabled={busy} onClick={onClose}>Đóng</button></div>
  </form>;
}

function TextField({ name, label, row, max, pattern, required = true, defaultValue = '' }) {
  return <label>{label}<input name={name} maxLength={max} defaultValue={row[name] ?? defaultValue} required={required} pattern={pattern} /></label>;
}
