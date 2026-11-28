import { useCallback, useRef, useState } from 'react';
import { travelApi } from '../api/travel-api.js';
import { useResource } from './use-resource.js';

const pageSize = 30;

export function useQueue(section) {
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const load = useCallback(signal => travelApi.queue(section, page, signal), [section, page]);
  const state = useResource(load, [section, page, revision].join(':'));
  return { ...state, page, setPage, canNext: state.data?.length === pageSize, refresh: () => setRevision(value => value + 1) };
}

export function useDirectory(section, enabled = true) {
  const load = useCallback(async signal => {
    const items = [];
    for (let page = 1; page <= 10000; page += 1) {
      const rows = await travelApi.queue(section, page, signal);
      items.push(...rows);
      if (rows.length < pageSize) return items;
    }
    return items;
  }, [section]);
  return useResource(load, enabled ? section : null);
}

export function useSave(afterSave) {
  const pending = useRef(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function save(operation) {
    if (pending.current) return;
    pending.current = true;
    setBusy(true);
    setError('');
    try { await operation(); afterSave(); }
    catch (failure) { setError(failure.message); }
    finally { setBusy(false); pending.current = false; }
  }
  return { save, error, busy, clear: () => setError('') };
}
