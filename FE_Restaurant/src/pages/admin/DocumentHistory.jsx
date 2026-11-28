import React, { useState } from 'react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { Field, Notice, PageNav, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useRequestId } from '../../hooks/useRequestId.js';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { currency, dateTime, quantityText } from '../../models/restaurant.js';

function ReverseSale({ id, onReversed }) {
  const [open, setOpen] = useState(false);
  const action = useAction();
  const requestIdFor = useRequestId();

  function submit(event) {
    event.preventDefault();
    const note = new FormData(event.currentTarget).get('note');
    void action.run(async () => {
      await restaurantApi.reverseSale(id, { note, requestId: requestIdFor({ id, note }) });
      onReversed();
    });
  }

  if (!open) return <button type="button" className="button button-secondary" onClick={() => setOpen(true)}>{vi.sales.reverse}</button>;
  return <form onSubmit={submit} className="reverse-form">
    <Field label={vi.sales.reverseNote}><textarea name="note" maxLength={400} rows={2} required /></Field>
    <Notice error={action.error} />
    <div className="form-actions">
      <button type="submit" className="button" disabled={action.pending}>{action.pending ? vi.common.waiting : vi.sales.reverseConfirm}</button>
      <button type="button" className="button button-secondary" disabled={action.pending} onClick={() => setOpen(false)}>{vi.common.cancel}</button>
    </div>
  </form>;
}

function DocumentDetail({ id, onClose, onReversed }) {
  const resource = useResource(signal => restaurantApi.document(id, signal), id);
  const detail = resource.data;

  return <section className="admin-panel document-detail">
    <div className="panel-header"><h2>{vi.stock.detail}{detail && ' · ' + vi.kinds[detail.document.kind]}</h2>
      <button type="button" className="button button-secondary" onClick={onClose}>{vi.common.cancel}</button></div>
    <ResourceState resource={resource} />
    {detail && <>
      <p>{dateTime(detail.document.createdAtUtc)}{detail.document.note && ' · ' + detail.document.note}</p>
      {detail.saleLines.length > 0 && <div className="table-scroll"><table>
        <thead><tr><th>{vi.sales.item}</th><th>{vi.sales.qty}</th><th>{vi.catalog.price}</th></tr></thead>
        <tbody>{detail.saleLines.map(line => <tr key={line.menuItemId}>
          <td>{line.name}</td><td>{line.quantity}</td><td>{currency(line.unitPrice)}</td>
        </tr>)}</tbody>
      </table></div>}
      <div className="table-scroll"><table>
        <thead><tr><th>{vi.catalog.ingredients}</th><th>{vi.stock.delta}</th><th>{vi.stock.end}</th></tr></thead>
        <tbody>{detail.stockLines.map(line => <tr key={line.ingredientId}>
          <td>{line.name}</td><td>{line.delta > 0 ? '+' : ''}{quantityText(line.delta)} {line.unit}</td>
          <td>{quantityText(line.balanceAfter)} {line.unit}</td>
        </tr>)}</tbody>
      </table></div>
      {detail.document.kind === 'Sale' && !detail.document.isReversed && <ReverseSale id={id} onReversed={onReversed} />}
    </>}
  </section>;
}

export default function DocumentHistory({ ingredients, salesOnly = false, version, onStockChanged }) {
  const [kind, setKind] = useState('');
  const [ingredient, setIngredient] = useState('');
  const [page, setPage] = useState(1);
  const [id, setId] = useState('');
  const [message, setMessage] = useState('');
  const filter = salesOnly ? 'Sale' : kind;
  const resource = useResource(signal => restaurantApi.documents({ kind: filter, page, ingredientId: ingredient }, signal),
    JSON.stringify([filter, page, ingredient, version]));

  function resetFilter(setter, value) {
    setter(value);
    setPage(1);
    setId('');
  }

  return <>
    <Notice success={message} />
    {id && <DocumentDetail id={id} key={id} onClose={() => setId('')} onReversed={() => {
      setId('');
      setMessage(vi.sales.reversed);
      onStockChanged();
    }} />}
    <section className="admin-panel">
      <div className="panel-header"><h2>{salesOnly ? vi.sales.history : vi.stock.ledger}</h2></div>
      {!salesOnly && <div className="filter-row">
        <Field label={vi.stock.type}><select value={kind} onChange={event => resetFilter(setKind, event.target.value)}>
          <option value="">{vi.common.all}</option>
          {Object.entries(vi.kinds).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
        </select></Field>
        <Field label={vi.catalog.ingredients}><select value={ingredient} onChange={event => resetFilter(setIngredient, event.target.value)}>
          <option value="">{vi.stock.allIngredients}</option>
          {ingredients.map(row => <option key={row.id} value={row.id}>{row.name}</option>)}
        </select></Field>
      </div>}
      <ResourceState resource={resource} />
      {resource.data && <>
        {resource.data.items.length > 0 ? <div className="table-scroll"><table>
          <thead><tr><th>{vi.admin.time}</th><th>{vi.stock.type}</th>
            <th>{salesOnly ? vi.sales.total : vi.stock.reference}</th><th>{vi.admin.action}</th></tr></thead>
          <tbody>{resource.data.items.map(row => <tr key={row.id}>
            <td>{dateTime(row.createdAtUtc)}</td>
            <td><strong>{vi.kinds[row.kind]}</strong>{row.isReversed && <small>{vi.sales.voided}</small>}</td>
            <td>{salesOnly ? currency(row.total) : row.reference || row.tableCode || '—'}</td>
            <td><button className="button button-secondary" type="button" onClick={() => { setMessage(''); setId(row.id); }}>{vi.stock.detail}</button></td>
          </tr>)}</tbody>
        </table></div> : <p>{vi.common.noData}</p>}
        <PageNav page={page} hasMore={resource.data.hasMore} onChange={value => { setPage(value); setId(''); }} />
      </>}
    </section>
  </>;
}
