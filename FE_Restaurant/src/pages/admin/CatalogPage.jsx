import React, { useState } from 'react';
import { Plus } from 'lucide-react';
import { restaurantApi } from '../../api/restaurant-api.js';
import { EntryLines } from '../../components/EntryLines.jsx';
import { Field, Notice, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { currency, minuteLabel, quantityText } from '../../models/restaurant.js';

const tabs = ['settings', 'categories', 'dishes', 'tables', 'ingredients'];
const definitions = {
  categories: {
    initial: { name: '', sortOrder: 10, isActive: true },
    fields: [['name', 'name', 80], ['sortOrder', 'order', { min: 0, max: 9999 }]],
    summary: item => String(item.sortOrder),
  },
  dishes: {
    initial: { name: '', categoryId: '', description: '', imagePath: '', price: 0, isActive: true },
    fields: [['name', 'name', 100], ['categoryId', 'category', 'category'], ['price', 'price', { min: 0, max: 1000000000 }],
      ['imagePath', 'image', 240], ['description', 'description', 'description']],
    summary: item => currency(item.price),
  },
  tables: {
    initial: { code: '', area: '', seats: 4, isActive: true },
    fields: [['code', 'code', 24], ['area', 'area', 80], ['seats', 'seats', { min: 1, max: 100 }]],
    summary: item => item.area + ' · ' + item.seats + ' ' + vi.public.seats,
  },
  ingredients: {
    initial: { code: '', name: '', unit: '', reorderLevel: 0, isActive: true },
    fields: [['code', 'code', 24], ['name', 'name', 100], ['unit', 'unit', 16],
      ['reorderLevel', 'threshold', { min: 0, max: 1000000000, step: 0.001 }]],
    summary: item => quantityText(item.onHand) + ' ' + item.unit,
  },
};

function HourSelect({ id, name, value, closing }) {
  return <select id={id} name={name} defaultValue={value}>
    {Array.from({ length: 49 }, (_, index) => index * 30).filter(minute => closing ? minute > 0 : minute < 1440)
      .map(minute => <option value={minute} key={minute}>{minuteLabel(minute)}</option>)}
  </select>;
}

function ProfileForm({ profile, onSaved }) {
  const action = useAction();
  function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    void action.run(async () => {
      await restaurantApi.saveProfile({
        name: form.get('name'), address: form.get('address'), phone: form.get('phone'),
        opensAtMinute: Number(form.get('opensAtMinute')), closesAtMinute: Number(form.get('closesAtMinute')),
        bookingMinutes: Number(form.get('bookingMinutes')),
      });
      onSaved();
    });
  }
  return <form className="admin-panel editor-panel" onSubmit={submit}>
    <h2>{vi.catalog.settings}</h2>
    <fieldset className="form-grid" disabled={action.pending}>
      <Field label={vi.catalog.name}><input name="name" defaultValue={profile.name} maxLength={100} required /></Field>
      <Field label={vi.catalog.phone}><input name="phone" type="tel" defaultValue={profile.phone} maxLength={24} /></Field>
      <Field label={vi.catalog.address} wide><input name="address" defaultValue={profile.address} maxLength={240} /></Field>
      <Field label={vi.catalog.opens}><HourSelect name="opensAtMinute" value={profile.opensAtMinute} /></Field>
      <Field label={vi.catalog.closes}><HourSelect name="closesAtMinute" value={profile.closesAtMinute} closing /></Field>
      <Field label={vi.catalog.duration}><input name="bookingMinutes" type="number" defaultValue={profile.bookingMinutes}
        min="30" max="240" step="15" required /></Field>
    </fieldset>
    <Notice error={action.error} />
    <button type="submit" className="button" disabled={action.pending}>{action.pending ? vi.common.waiting : vi.common.save}</button>
  </form>;
}

function CatalogInput({ name, label, type, item, categories }) {
  let control;
  if (type === 'category') {
    control = <select name={name} defaultValue={item[name]} required><option value="">{vi.common.selected}</option>
      {categories.map(category => <option key={category.id} value={category.id}>{category.name}</option>)}
    </select>;
  } else if (type === 'description') {
    control = <textarea name={name} maxLength={400} rows={3} defaultValue={item[name]} />;
  } else if (typeof type === 'object') {
    control = <input type="number" name={name} {...type} defaultValue={item[name]} required />;
  } else {
    control = <input type="text" name={name} defaultValue={item[name]} maxLength={type} required={name !== 'imagePath'} />;
  }
  return <Field label={vi.catalog[label]} wide={name === 'description'}>{control}</Field>;
}

function CatalogEditor({ tab, selected, catalog, onSaved, onClose }) {
  const definition = definitions[tab];
  const item = selected || definition.initial;
  const [lines, setLines] = useState(() => (catalog.recipes[selected?.id] || []).map(line => ({
    id: line.ingredientId, key: line.ingredientId, quantity: line.quantity,
  })));
  const action = useAction();

  function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const data = Object.fromEntries(definition.fields.map(([name, , type]) =>
      [name, typeof type === 'object' ? Number(form.get(name)) : form.get(name)]));
    data.isActive = form.has('isActive');
    if (tab === 'dishes') data.recipe = lines.map(line => ({ ingredientId: line.id, quantity: Number(line.quantity) }));
    void action.run(async () => {
      await restaurantApi.saveEntry(tab, selected?.id, data);
      onSaved();
    });
  }

  return <form className="admin-panel editor-panel" onSubmit={submit}>
    <div className="panel-header"><h2>{selected ? vi.common.edit : vi.common.add} · {vi.catalog[tab]}</h2>
      <button type="button" className="button button-secondary" onClick={onClose} disabled={action.pending}>{vi.common.cancel}</button>
    </div>
    <fieldset disabled={action.pending}>
      <div className="form-grid">
        {definition.fields.map(([name, label, type]) =>
          <CatalogInput key={name} name={name} label={label} type={type} item={item} categories={catalog.categories} />)}
        <label className="check-field"><input name="isActive" type="checkbox" defaultChecked={item.isActive} />{vi.catalog.status}</label>
      </div>
      {tab === 'dishes' && <>
        <p className="muted">{vi.catalog.recipeHint}</p>
        <EntryLines lines={lines} onChange={setLines} title={vi.catalog.recipe} selectionLabel={vi.catalog.ingredients}
          quantityLabel={vi.stock.qty} min={0.001} max={1000000000} step={0.001} options={catalog.ingredients.map(ingredient =>
            ({ id: ingredient.id, label: ingredient.name, unit: ingredient.unit }))} />
      </>}
    </fieldset>
    <Notice error={action.error} />
    <button className="button" type="submit" disabled={action.pending}>{action.pending ? vi.common.waiting : vi.common.save}</button>
  </form>;
}

export default function CatalogPage() {
  const catalog = useResource(restaurantApi.catalog);
  const [tab, setTab] = useState('settings');
  const [edition, setEdition] = useState(null);
  const [message, setMessage] = useState('');
  function open(value) {
    setMessage('');
    setEdition(value);
  }
  function complete() {
    setEdition(null);
    setMessage(vi.common.saved);
    catalog.refresh();
  }

  return <>
    <header className="admin-heading"><div><h1>{vi.admin.catalog}</h1><p>{vi.catalog.intro}</p></div></header>
    <div className="admin-tabs">{tabs.map(value => <button type="button" key={value} aria-pressed={tab === value}
      onClick={() => { setTab(value); open(null); }}>{vi.catalog[value]}</button>)}</div>
    <Notice success={message} />
    <ResourceState resource={catalog} />
    {catalog.data && (tab === 'settings' ? <ProfileForm profile={catalog.data.profile} onSaved={complete} /> : <>
      {edition && <CatalogEditor key={edition.row?.id || tab} tab={tab} selected={edition.row} catalog={catalog.data}
        onClose={() => setEdition(null)} onSaved={complete} />}
      <section className="admin-panel">
        <div className="panel-header"><h2>{vi.catalog[tab]}</h2><button type="button" className="button" onClick={() => open({})}>
          <Plus size={18} /> {vi.common.add}
        </button></div>
        {catalog.data[tab].length ? <ul className="catalog-list">
          {catalog.data[tab].map(row => <li key={row.id}>
            <div><strong>{row.name || row.code}</strong>
              <small>{definitions[tab].summary(row)}{tab === 'dishes' && ' · ' + (catalog.data.recipes[row.id]?.length || 0) + ' ' + vi.catalog.countLines}</small>
            </div>
            <span className="status-tag" data-status={row.isActive ? 'Confirmed' : 'Inactive'}>
              {row.isActive ? vi.common.active : vi.common.inactive}
            </span>
            <button type="button" className="button button-secondary" onClick={() => open({ row })}>{vi.common.edit}</button>
          </li>)}
        </ul> : <p>{vi.common.noData}</p>}
      </section>
    </>)}
  </>;
}
