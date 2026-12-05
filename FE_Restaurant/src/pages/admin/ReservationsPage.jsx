import React, { useState } from 'react';
import { RefreshCw } from 'lucide-react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { Field, Notice, PageNav, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { clockTime, dateTime, localDate, reservationActions } from '../../models/restaurant.js';

function AssignTable({ reservation, tableId, setTableId }) {
  const available = useResource(signal => restaurantApi.tables(reservation.id, signal), reservation.id);
  return <>
    <ResourceState resource={available} />
    {available.data?.length ? <Field label={vi.admin.assignTable}>
      <select value={tableId} onChange={event => setTableId(event.target.value)} required>
        <option value="">{vi.common.selected}</option>
        {available.data.map(table => <option key={table.id} value={table.id}>{table.code} · {table.area} · {table.seats} {vi.public.seats}</option>)}
      </select>
    </Field> : available.data && <Notice>{vi.admin.noAvailableTable}</Notice>}
  </>;
}

function ReservationEditor({ reservation, onClose, onSaved }) {
  const actions = reservationActions[reservation.status] || [];
  const [next, setNext] = useState(actions[0] || '');
  const [tableId, setTableId] = useState(reservation.diningTableId || '');
  const action = useAction();

  function submit(event) {
    event.preventDefault();
    if (!next || (next === 'Confirmed' && !tableId)) return;
    void action.run(async () => {
      await restaurantApi.updateReservation(reservation.id, {
        status: next, diningTableId: next === 'Confirmed' ? tableId : null,
        expectedStatus: reservation.status, expectedDiningTableId: reservation.diningTableId,
      });
      onSaved();
    });
  }

  return <form className="admin-panel editor-panel" onSubmit={submit}>
    <div className="panel-header"><h2>{reservation.name} · {reservation.code}</h2>
      <button type="button" className="button button-secondary" onClick={onClose} disabled={action.pending}>{vi.common.cancel}</button>
    </div>
    <div className="reservation-meta">
      <span>{dateTime(reservation.startsAtUtc)} – {clockTime(reservation.endsAtUtc)}</span>
      <span>{reservation.guests} {vi.public.seats}</span>
      {reservation.phone && <a href={'tel:' + reservation.phone.replace(/[^+\d]/g, '')}>{reservation.phone}</a>}
      {reservation.isWalkIn && <span>Khách vãng lai</span>}
      <span className="status-tag" data-status={reservation.status}>{vi.status[reservation.status]}</span>
    </div>
    {reservation.note && <p>{reservation.note}</p>}
    {actions.length > 0 && <>
      <fieldset className="form-grid" disabled={action.pending}>
        <Field label={vi.admin.operation}>
          <select value={next} onChange={event => setNext(event.target.value)}>
            {actions.map(status => <option key={status} value={status}>
              {status === 'Confirmed' && reservation.status === 'Confirmed' ? vi.admin.changeTable : vi.verbs[status]}
            </option>)}
          </select>
        </Field>
        {next === 'Confirmed' && <AssignTable reservation={reservation} tableId={tableId} setTableId={setTableId} />}
      </fieldset>
      <Notice error={action.error} />
      <button type="submit" className="button" disabled={action.pending || (next === 'Confirmed' && !tableId)}>
        {action.pending ? vi.common.waiting : vi.common.save}
      </button>
    </>}
  </form>;
}

export default function ReservationsPage() {
  // #region State
  const [date, setDate] = useState(localDate);
  const [status, setStatus] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState(null);
  const [message, setMessage] = useState('');
  const resource = useResource(signal => restaurantApi.reservations({ date, status, search, page }, signal), JSON.stringify([date, status, search, page]), 30000);
  // #endregion

  // #region Handlers
  function changeDate(value) {
    setDate(value);
    setPage(1);
    setSelected(null);
  }

  function submitSearch(event) {
    event.preventDefault();
    setSearch(searchInput.trim());
    setPage(1);
    setSelected(null);
  }
  // #endregion

  return <>
    <header className="admin-heading"><div><h1>{vi.admin.reservations}</h1><p>{vi.admin.reservationIntro}</p></div>
      <button className="button button-secondary" type="button" onClick={resource.refresh}><RefreshCw size={16} />{vi.common.refresh}</button>
    </header>
    <Notice success={message} />
    <form className="admin-panel filter-panel" onSubmit={submitSearch} role="search">
      <Field label={vi.admin.reservationSearch}><input type="search" value={searchInput} maxLength={100}
        onChange={event => setSearchInput(event.target.value)} /></Field>
      <button type="submit" className="button button-secondary">{vi.admin.findReservation}</button>
      <Field label={vi.admin.date}><input type="date" value={date} onChange={event => changeDate(event.target.value)} /></Field>
      <Field label={vi.admin.status}><select value={status} onChange={event => { setStatus(event.target.value); setPage(1); setSelected(null); }}>
        <option value="">{vi.common.all}</option>
        {Object.entries(vi.status).map(([value, label]) => <option value={value} key={value}>{label}</option>)}
      </select></Field>
      <button type="button" className="button button-secondary" onClick={() => changeDate(localDate(1))}>{vi.admin.jumpTomorrow}</button>
      <button type="button" className="button button-secondary" onClick={() => changeDate('')}>{vi.admin.clearDate}</button>
    </form>
    {selected && <ReservationEditor key={selected.id} reservation={selected} onClose={() => setSelected(null)} onSaved={() => {
      setSelected(null);
      setMessage(vi.common.saved);
      resource.refresh();
    }} />}
    <ResourceState resource={resource} />
    {resource.data && <section className="admin-panel">
      {resource.data.items.length ? <div className="table-scroll"><table><thead><tr>
        <th>{vi.admin.guest}</th><th>{vi.admin.time}</th><th>{vi.booking.guests}</th><th>{vi.admin.table}</th><th>{vi.admin.status}</th><th>{vi.admin.action}</th>
      </tr></thead><tbody>{resource.data.items.map(reservation => <tr key={reservation.id}>
        <td><strong>{reservation.name}</strong><small>{reservation.code}{reservation.isWalkIn ? ' · Khách vãng lai' : ''}</small></td>
        <td>{dateTime(reservation.startsAtUtc)}</td><td>{reservation.guests}</td>
        <td>{reservation.tableCode || '—'}</td>
        <td><span className="status-tag" data-status={reservation.status}>{vi.status[reservation.status]}</span></td>
        <td><button type="button" className="button button-secondary" onClick={() => { setSelected(reservation); setMessage(''); }}>{vi.admin.open}</button></td>
      </tr>)}</tbody></table></div> : <p>{vi.admin.noReservations}</p>}
      <PageNav page={page} hasMore={resource.data.hasMore} onChange={value => { setPage(value); setSelected(null); }} />
    </section>}
  </>;
}
