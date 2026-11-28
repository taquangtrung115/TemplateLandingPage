import { useRef, useState } from 'react';

export function useAction() {
  const locked = useRef(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState('');
  async function run(action) {
    if (locked.current) return;
    locked.current = true;
    setPending(true);
    setError('');
    try { await action(); }
    catch (failure) { setError(failure.message); }
    finally { locked.current = false; setPending(false); }
  }
  return { run, pending, error, clear: () => setError('') };
}
