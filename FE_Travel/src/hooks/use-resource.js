import { useEffect, useState } from 'react';

export function useResource(load, key) {
  const [state, setState] = useState({ key: null, data: null, error: '', status: null });
  useEffect(() => {
    if (key === null) return;
    const controller = new AbortController();
    load(controller.signal).then(data => {
      if (!controller.signal.aborted) setState({ key, data, error: '', status: null });
    }).catch(error => {
      if (!controller.signal.aborted) setState({ key, data: null, error: error.message, status: error.status });
    });
    return () => controller.abort();
  }, [key, load]);
  return state.key === key ? { ...state, loading: false } : { data: null, error: '', status: null, loading: key !== null };
}
