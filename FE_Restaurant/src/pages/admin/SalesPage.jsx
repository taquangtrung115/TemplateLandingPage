import React, { useState } from 'react';
import { Plus } from 'lucide-react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { blankLine, EntryLines } from '../../components/EntryLines.jsx';
import { Field, Notice, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useRequestId } from '../../hooks/useRequestId.js';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { currency } from '../../models/restaurant.js';
import DocumentHistory from './DocumentHistory.jsx';

function SaleForm({ dishes, tables, onClose, onPosted }) {
  const [lines, setLines] = useState(() => [blankLine()]);
  const action = useAction();
  const requestIdFor = useRequestId();
  const prices = new Map(dishes.map(row => [row.id, row.price]));
  const total = lines.reduce((sum, line) => sum + (prices.get(line.id) || 0) * Number(line.quantity), 0);

  function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const data = { diningTableId: form.get('table') || null, note: form.get('note'),
      lines: lines.map(line => ({ menuItemId: line.id, quantity: Number(line.quantity) })) };
    void action.run(async () => {
      await restaurantApi.postSale({ ...data, requestId: requestIdFor(data) });
      onPosted();
    });
  }

  return <form className="admin-panel editor-panel" onSubmit={submit}>
    <div className="panel-header"><h2>{vi.sales.new}</h2>
      <button type="button" className="button button-secondary" onClick={onClose} disabled={action.pending}>{vi.common.cancel}</button>
    </div>
    <fieldset disabled={action.pending}>
      <div className="form-grid">
        <Field label={vi.sales.table}><select name="table"><option value="">{vi.sales.walkIn}</option>
          {tables.map(table => <option key={table.id} value={table.id}>{table.code} · {table.area}</option>)}
        </select></Field>
        <Field label={vi.common.note} wide><textarea name="note" maxLength={400} rows={2} /></Field>
      </div>
      <EntryLines lines={lines} onChange={setLines} title={vi.catalog.dishes} selectionLabel={vi.sales.item}
        quantityLabel={vi.sales.qty} max={100} options={dishes.map(row => ({ id: row.id, label: row.name + ' · ' + currency(row.price) }))} />
    </fieldset>
    <Notice error={action.error} />
    <div className="sales-total"><span>{vi.sales.estimated} <strong>{currency(total)}</strong></span>
      <button className="button" type="submit" disabled={action.pending || !lines.length}>
        {action.pending ? vi.common.waiting : vi.sales.create}
      </button>
    </div>
  </form>;
}

export default function SalesPage() {
  const resource = useResource(restaurantApi.saleOptions);
  const [version, setVersion] = useState(0);
  const [editing, setEditing] = useState(false);
  const [message, setMessage] = useState('');
  const dishes = resource.data?.dishes || [];
  const tables = resource.data?.tables || [];

  function refresh() {
    resource.refresh();
    setVersion(value => value + 1);
  }

  return <>
    <header className="admin-heading"><div><h1>{vi.admin.sales}</h1><p>{vi.sales.intro}</p></div>
      <button type="button" className="button" disabled={!dishes.length} onClick={() => { setMessage(''); setEditing(true); }}><Plus size={18} />{vi.sales.new}</button>
    </header>
    <Notice success={message} />
    <ResourceState resource={resource} />
    {editing && <SaleForm dishes={dishes} tables={tables} onClose={() => setEditing(false)} onPosted={() => {
      setEditing(false);
      setMessage(vi.sales.posted);
      refresh();
    }} />}
    <DocumentHistory salesOnly ingredients={[]} version={version} onStockChanged={refresh} />
  </>;
}
