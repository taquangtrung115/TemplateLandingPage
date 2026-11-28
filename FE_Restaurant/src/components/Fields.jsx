import React, { cloneElement, useId } from 'react';
import { vi } from '../i18n/vi.js';

export function Field({ label, children, wide = false }) {
  const generatedId = useId();
  const id = children.props.id || generatedId;
  return <div className={wide ? 'field field-wide' : 'field'}>
    <label htmlFor={id}>{label}</label>
    {cloneElement(children, { id })}
  </div>;
}

export function Notice({ error, success, children }) {
  if (!error && !success && !children) return null;
  return <div className={error ? 'notice notice-error' : 'notice'} role={error ? 'alert' : 'status'}>
    {error || success || children}
  </div>;
}

export function ResourceState({ resource }) {
  if (resource.loading) return <Notice>{vi.common.loading}</Notice>;
  if (!resource.error) return null;
  return <div className="resource-error">
    <Notice error={resource.error} />
    <button type="button" className="button button-secondary" onClick={resource.refresh}>{vi.common.retry}</button>
  </div>;
}

export function PageNav({ page, hasMore, onChange }) {
  if (page === 1 && !hasMore) return null;
  return <nav className="pagination" aria-label={vi.common.page}>
    <button type="button" className="button button-secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>{vi.common.previous}</button>
    <span>{vi.common.page} {page}</span>
    <button type="button" className="button button-secondary" disabled={!hasMore} onClick={() => onChange(page + 1)}>{vi.common.next}</button>
  </nav>;
}
