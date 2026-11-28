import { useRef } from 'react';
import { newRequestId } from '../utils/workspace.js';

export function useRequestId() {
  const current = useRef(null);

  return payload => {
    const key = JSON.stringify(payload);
    if (current.current?.key !== key) current.current = { key, id: newRequestId() };
    return current.current.id;
  };
}
