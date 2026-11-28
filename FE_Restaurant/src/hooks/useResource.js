import { useCallback, useEffect, useRef, useState } from 'react';

export function useResource(loader, key = '', pollMilliseconds = 0) {
  const [state, setState] = useState({ data: null, error: '', loading: true });
  const [version, setVersion] = useState(0);
  const refresh = useCallback(() => setVersion(value => value + 1), []);
  const load = useRef(loader);

  useEffect(() => { load.current = loader; }, [loader]);
  useEffect(() => {
    const controller = new AbortController();
    let running = false;
    async function run(showLoading) {
      if (running) return;
      running = true;
      if (showLoading) setState({ data: null, error: '', loading: true });
      try {
        const data = await load.current(controller.signal);
        if (!controller.signal.aborted) setState({ data, error: '', loading: false });
      } catch (error) {
        if (!controller.signal.aborted) setState(previous => ({ ...previous, error: error.message, loading: false }));
      } finally {
        running = false;
      }
    }
    void run(true);
    const timer = pollMilliseconds ? window.setInterval(() => void run(false), pollMilliseconds) : undefined;
    return () => {
      controller.abort();
      window.clearInterval(timer);
    };
  }, [key, version, pollMilliseconds]);

  return { ...state, refresh };
}
