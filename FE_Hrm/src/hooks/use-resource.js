import { useEffect, useState } from 'react';

export function useResource(load, key, enabled = true) {
  const [version, setVersion] = useState(0);
  const [state, setState] = useState({ key: null, data: null, error: '' });
  useEffect(() => {
    if (!enabled) return;
    const controller = new AbortController();
    setState(previous => previous.key === key ? { ...previous, error: '' } : { key, data: null, error: '' });
    Promise.resolve().then(() => load(controller.signal)).then(data => {
      if (!controller.signal.aborted) setState({ key, data, error: '' });
    }).catch(error => {
      if (!controller.signal.aborted && error.name !== 'AbortError') setState({ key, data: null, error: error.message, status: error.status });
    });
    return () => controller.abort();
    // Callers include every query parameter in the resource key.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, version, enabled]);
  const current = key === state.key ? state : { data: null, error: '' };
  return { ...current, loading: enabled && current.data === null && !current.error, refresh: () => setVersion(value => value + 1) };
}
