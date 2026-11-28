import React, { useState } from 'react';
import { Plus } from 'lucide-react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { blankLine, EntryLines } from '../../components/EntryLines.jsx';
import { Field, Notice, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useRequestId } from '../../hooks/useRequestId.js';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { quantityText } from '../../models/restaurant.js';
import DocumentHistory from './DocumentHistory.jsx';

const kinds = ['Receipt', 'Issue', 'Count'];

function StockForm({ ingredients, onClose, onPosted }) {
  const [kind, setKind] = useState('Receipt');
  const [lines, setLines] = useState(() => [blankLine()]);
  const action = useAction();
  const requestIdFor = useRequestId();

  function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const data = { kind, reference: form.get('reference'), note: form.get('note'),
      lines: lines.map(line => ({ ingredientId: line.id, quantity: Number(line.quantity) })) };
    void action.run(async () => {
      await restaurantApi.postStock({ ...data, requestId: requestIdFor(data) });
      onPosted();
    });
  }

  return <form className="admin-panel editor-panel" onSubmit={submit}>
    <div className="panel-header"><h2>{vi.stock.create}</h2>
      <button className="button button-secondary" type="button" disabled={action.pending} onClick={onClose}>{vi.common.cancel}</button>
    </div>
    <p className="muted">{vi.stock.confirmHint}</p>
    <fieldset disabled={action.pending}>
      <div className="form-grid">
        <Field label={vi.stock.type}><select value={kind} onChange={event => setKind(event.target.value)}>
          {kinds.map(value => <option value={value} key={value}>{vi.kinds[value]}</option>)}
        </select></Field>
        <Field label={vi.stock.reference}><input name="reference" maxLength={80} /></Field>
        <Field label={vi.common.note} wide><textarea name="note" rows={2} maxLength={400} /></Field>
      </div>
      <EntryLines lines={lines} onChange={setLines} title={vi.stock.lines} selectionLabel={vi.catalog.ingredients}
        quantityLabel={kind === 'Count' ? vi.stock.counted : vi.stock.qty} min={kind === 'Count' ? 0 : 0.001} max={1000000000} step={0.001}
        options={ingredients.map(row => ({ id: row.id, label: row.code + ' · ' + row.name, unit: row.unit }))} />
    </fieldset>
    <Notice error={action.error} />
    <button type="submit" className="button" disabled={action.pending || !lines.length}>{action.pending ? vi.common.waiting : vi.stock.confirm}</button>
  </form>;
}

export default function InventoryPage() {
  const resource = useResource(restaurantApi.ingredients);
  const [version, setVersion] = useState(0);
  const [editing, setEditing] = useState(false);
  const [low, setLow] = useState(false);
  const [message, setMessage] = useState('');
  const ingredients = resource.data || [];
  const active = ingredients.filter(row => row.isActive);
  const shown = low ? active.filter(row => row.onHand <= row.reorderLevel) : ingredients;

  function refresh() {
    resource.refresh();
    setVersion(value => value + 1);
  }

  return <>
    <header className="admin-heading"><div><h1>{vi.admin.stock}</h1><p>{vi.stock.intro}</p></div>
      <button className="button" type="button" disabled={!active.length} onClick={() => { setMessage(''); setEditing(true); }}><Plus size={18} />{vi.stock.create}</button>
    </header>
    <Notice success={message} />
    <ResourceState resource={resource} />
    {editing && <StockForm ingredients={active} onClose={() => setEditing(false)} onPosted={() => {
      setEditing(false);
      setMessage(vi.stock.posted);
      refresh();
    }} />}
    {resource.data && <section className="admin-panel">
      <div className="panel-header"><h2>{vi.stock.balance}</h2>
        <label className="check-field"><input type="checkbox" checked={low} onChange={event => setLow(event.target.checked)} />{vi.stock.low}</label></div>
      {shown.length ? <div className="table-scroll"><table><thead><tr>
        <th>{vi.catalog.code}</th><th>{vi.catalog.name}</th><th>{vi.stock.onHand}</th><th>{vi.catalog.threshold}</th><th>{vi.admin.status}</th>
      </tr></thead><tbody>{shown.map(row => <tr key={row.id}>
        <td>{row.code}</td><td>{row.name}</td><td><strong>{quantityText(row.onHand)}</strong> {row.unit}</td>
        <td>{quantityText(row.reorderLevel)} {row.unit}</td><td>{!row.isActive ? vi.common.inactive : row.onHand <= row.reorderLevel
          ? <span className="status-tag" data-status="Pending">{vi.stock.low}</span> : vi.common.active}</td>
      </tr>)}</tbody></table></div> : <p>{vi.common.noData}</p>}
    </section>}
    <DocumentHistory ingredients={ingredients} version={version} onStockChanged={refresh} />
  </>;
}
