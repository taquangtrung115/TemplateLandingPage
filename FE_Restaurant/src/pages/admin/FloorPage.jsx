import { useRef, useState } from 'react';
import { RefreshCw } from 'lucide-react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { Field, Notice, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useResource } from '../../hooks/useResource.js';
import { clockTime, dateTime } from '../../models/restaurant.js';
import { newRequestId } from '../../utils/workspace.js';

function WalkInForm({ table, maxMinutes, onSaved, onClose }) {
  const action = useAction();
  const request = useRef(null);
  const [minutes, setMinutes] = useState(() => Math.min(60, maxMinutes));

  function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const data = { tableId: table.id, name: form.get('name'), guests: Number(form.get('guests')), minutes };
    const signature = JSON.stringify(data);
    if (request.current?.signature !== signature) request.current = { signature, id: newRequestId() };
    void action.run(async () => {
      await restaurantApi.seatWalkIn({ ...data, requestId: request.current.id });
      onSaved('Đã nhận khách vãng lai.');
    });
  }

  return <form className="admin-panel editor-panel" onSubmit={submit}>
    <div className="panel-header"><h2>Nhận khách · {table.code}</h2>
      <button type="button" className="button button-secondary" disabled={action.pending} onClick={onClose}>Đóng</button>
    </div>
    <fieldset className="form-grid" disabled={action.pending}>
      <Field label="Tên đoàn (tùy chọn)"><input name="name" maxLength={100} /></Field>
      <Field label="Số khách"><input name="guests" type="number" min={1} max={table.seats} defaultValue={Math.min(2, table.seats)} required /></Field>
      <Field label="Thời lượng (phút)"><select value={minutes} onChange={event => setMinutes(Number(event.target.value))} required>
        {Array.from({ length: maxMinutes / 15 }, (_, index) => (index + 1) * 15).map(value => <option key={value}>{value}</option>)}
      </select></Field>
    </fieldset>
    <Notice error={action.error} />
    <button type="submit" className="button" disabled={action.pending || minutes > maxMinutes}>{action.pending ? 'Đang lưu…' : 'Nhận khách'}</button>
  </form>;
}

function tableMinutes(table, floor) {
  if (!floor.isOpen || table.seated) return 0;
  const start = new Date(floor.observedAtUtc).getTime();
  const end = Math.min(new Date(floor.closesAtUtc).getTime(),
    table.nextReservation ? new Date(table.nextReservation.startsAtUtc).getTime() : Infinity);
  return Math.max(0, Math.min(180, Math.floor((end - start) / 900000) * 15));
}

export default function FloorPage() {
  const floor = useResource(restaurantApi.floor, 'floor', 20000);
  const action = useAction();
  const [selectedId, setSelectedId] = useState(null);
  const [area, setArea] = useState('');
  const [message, setMessage] = useState('');
  const selected = floor.data?.tables.find(table => table.id === selectedId);
  const minutes = selected ? tableMinutes(selected, floor.data) : 0;
  const areas = [...new Set(floor.data?.tables.map(table => table.area).filter(Boolean))];

  function saved(text) {
    setSelectedId(null);
    setMessage(text);
    floor.refresh();
  }

  function changeVisit(visit, table, status) {
    void action.run(async () => {
      await restaurantApi.updateReservation(visit.id, {
        status, expectedStatus: status === 'Completed' ? 'Seated' : 'Confirmed', expectedDiningTableId: table.id,
      });
      saved(status === 'Completed' ? 'Đã giải phóng bàn.' : 'Đã nhận khách đặt bàn.');
    });
  }

  return <>
    <header className="admin-heading"><div><h1>Sơ đồ bàn</h1><p>Theo dõi bàn đang phục vụ, lượt đặt tiếp theo và đón khách tại quán.</p></div>
      <button className="button button-secondary" type="button" onClick={floor.refresh}><RefreshCw size={16} />Cập nhật</button>
    </header>
    <Notice success={message} error={action.error} />
    <ResourceState resource={floor} />
    {selected && minutes > 0 && <WalkInForm key={selected.id} table={selected} maxMinutes={minutes} onClose={() => setSelectedId(null)} onSaved={saved} />}
    {selected && minutes === 0 && <Notice>Bàn vừa thay đổi. Chọn bàn trống khác để nhận khách.</Notice>}
    {floor.data && <>
      <div className="admin-panel filter-panel">
        <Field label="Khu vực"><select value={area} onChange={event => setArea(event.target.value)}>
          <option value="">Tất cả khu vực</option>
          {areas.map(name => <option key={name}>{name}</option>)}
        </select></Field>
        <p>{floor.data.isOpen ? 'Mở cửa đến ' + clockTime(floor.data.closesAtUtc) : 'Ngoài giờ mở cửa'} · Cập nhật {clockTime(floor.data.observedAtUtc)}</p>
      </div>
      {!floor.data.tables.length && <Notice>Chưa có bàn đang hoạt động.</Notice>}
      <div className="floor-grid">
        {floor.data.tables.filter(table => !area || area === table.area).map(table => {
          const next = table.nextReservation;
          const observed = new Date(floor.data.observedAtUtc).getTime();
          const canSeat = next && !table.seated && new Date(next.startsAtUtc).getTime() - observed <= 1800000;
          const walkIn = tableMinutes(table, floor.data);
          return <article key={table.id} className="admin-panel floor-table">
            <div className="panel-header"><div><h2>{table.code}</h2><span>{table.area} · {table.seats} chỗ</span></div>
              <span className="status-tag" data-status={table.seated ? 'Seated' : 'Confirmed'}>{table.seated ? 'Đang phục vụ' : 'Chưa có khách'}</span></div>
            {table.seated && <p><strong>{table.seated.name}</strong> · {table.seated.guests} khách<br />
              {new Date(table.seated.endsAtUtc).getTime() <= observed ? 'Đã quá giờ dự kiến ' : 'Dự kiến đến '}
              {clockTime(table.seated.endsAtUtc)}</p>}
            {next && <p>Đặt kế tiếp · <strong>{dateTime(next.startsAtUtc)}</strong><br />{next.name} · {next.guests} khách</p>}
            {table.seated && <button type="button" disabled={action.pending} className="button button-secondary"
              onClick={() => changeVisit(table.seated, table, 'Completed')}>Khách rời bàn</button>}
            {canSeat && <button type="button" disabled={action.pending} className="button"
              onClick={() => changeVisit(next, table, 'Seated')}>Nhận khách đặt bàn</button>}
            {walkIn > 0 && <button type="button" className="button button-secondary" onClick={() => setSelectedId(table.id)}>
              Khách vãng lai · tối đa {walkIn} phút
            </button>}
          </article>;
        })}
      </div>
    </>}
  </>;
}
