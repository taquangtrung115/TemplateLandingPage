import { useCallback, useState } from 'react';
import { travelApi } from '../../api/travel-api.js';
import { useDirectory, useSave } from '../../hooks/use-operations.js';
import { useResource } from '../../hooks/use-resource.js';
import { dateTime, localInput, statusText } from '../../utils/presentation.js';
import { QueueState } from './QueueState.jsx';

export default function AdminSchedule() {
  const guides = useDirectory('guides');
  const [filter, setFilter] = useState(null);
  const [version, setVersion] = useState(0);
  const refresh = () => setVersion(value => value + 1);
  const load = useCallback(signal => travelApi.schedule(filter.guideId, filter.from, filter.to, signal), [filter]);
  const schedule = useResource(load, filter ? JSON.stringify(filter) + version : null);
  const form = useSave(refresh);
  const now = new Date();

  function handleFilter(event) {
    event.preventDefault();
    const fields = Object.fromEntries(new FormData(event.currentTarget));
    setFilter({ guideId: fields.guideId, from: new Date(fields.from).toISOString(), to: new Date(fields.to).toISOString() });
  }

  function handleBlock(event) {
    event.preventDefault();
    const fields = Object.fromEntries(new FormData(event.currentTarget));
    form.save(() => travelApi.save('guide-blocks', null, {
      guideId: filter.guideId, startsAt: new Date(fields.start).toISOString(), endsAt: new Date(fields.end).toISOString(), reason: fields.reason,
    }));
  }

  return <div className="section-flow">
    <QueueState state={guides} />
    <form className="surface form-grid" onSubmit={handleFilter}>
      <div className="field"><label htmlFor="schedule-guide">Hướng dẫn viên</label>
        <select id="schedule-guide" name="guideId" required><option value="">Chọn hướng dẫn viên</option>
          {guides.data?.map(guide => <option value={guide.id} key={guide.id}>{guide.name}</option>)}</select>
      </div>
      <label>Từ<input name="from" type="datetime-local" defaultValue={localInput(now)} required /></label>
      <label>Đến<input name="to" type="datetime-local" defaultValue={localInput(new Date(now.getTime() + 30 * 86400000))} required /></label>
      <button className="action" disabled={guides.loading || !guides.data?.length}>Xem lịch</button>
    </form>
    <QueueState state={schedule} />
    {form.error && <p className="notice" role="alert">{form.error}</p>}
    {schedule.data?.length > 0 && <ol className="guide-calendar">{schedule.data.map(item => <li key={item.id}>
      <p className="ops-time">{dateTime(item.startsAtUtc)} – {dateTime(item.endsAtUtc)}</p>
      <div><strong>{item.title}</strong><p className="muted">{statusText[item.kind]}</p></div>
      {item.kind === 'Unavailable' && <button className="subtle" disabled={form.busy}
        onClick={() => form.save(() => travelApi.removeBlock(item.id))}>Bỏ lịch nghỉ</button>}
    </li>)}</ol>}
    {filter && <form className="surface form-stack" onSubmit={handleBlock}>
      <h2>Thêm lịch nghỉ</h2><p className="muted">{guides.data?.find(guide => guide.id === filter.guideId)?.name} · giờ của thiết bị</p>
      <div className="form-grid">
        <label>Bắt đầu<input name="start" type="datetime-local" required /></label><label>Kết thúc<input name="end" type="datetime-local" required /></label>
        <label>Lý do<input name="reason" maxLength="350" required /></label>
      </div>
      <button className="action" disabled={form.busy}>Lưu lịch nghỉ</button>
    </form>}
  </div>;
}
