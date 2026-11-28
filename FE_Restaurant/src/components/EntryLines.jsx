import React from 'react';
import { Plus, X } from 'lucide-react';
import { Field } from './Fields.jsx';
import { vi } from '../i18n/vi.js';

export function EntryLines({ lines, onChange, options, title, selectionLabel, quantityLabel, min = 1, max, step = 1, limit = 100 }) {
  function update(index, patch) {
    onChange(lines.map((line, lineIndex) => lineIndex === index ? { ...line, ...patch } : line));
  }

  return <div className="entry-lines">
    <h3>{title}</h3>
    {lines.map((line, index) => {
      const selected = options.find(option => option.id === line.id);
      const unavailable = new Set(lines.filter((_, lineIndex) => lineIndex !== index).map(row => row.id));
      return <div className="entry-line" key={line.key}>
        <Field label={selectionLabel}><select value={line.id} onChange={event => update(index, { id: event.target.value })} required>
          <option value="">{vi.common.selected}</option>
          {options.map(option => <option value={option.id} key={option.id} disabled={unavailable.has(option.id)}>{option.label}</option>)}
        </select></Field>
        <Field label={quantityLabel + (selected?.unit ? ' (' + selected.unit + ')' : '')}>
          <input type="number" min={min} max={max} step={step} value={line.quantity} required
            onChange={event => update(index, { quantity: event.target.value })} />
        </Field>
        <button className="button button-secondary icon-button" type="button" aria-label={vi.catalog.removeLine}
          onClick={() => onChange(lines.filter((_, lineIndex) => lineIndex !== index))}><X size={18} /></button>
      </div>;
    })}
    <button type="button" className="button button-secondary" disabled={lines.length >= Math.min(options.length, limit)}
      onClick={() => onChange([...lines, blankLine(String(min))])}><Plus size={17} />{vi.catalog.addLine}</button>
  </div>;
}

export function blankLine(quantity = '1') {
  return { key: crypto.randomUUID(), id: '', quantity };
}
