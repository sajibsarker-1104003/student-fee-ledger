import { useCallback, useRef, useState } from 'react';

/**
 * Double-click protection: the ref blocks a second call in the same tick
 * (before React has re-rendered the disabled button), `busy` drives the UI.
 */
export function useGuarded<A extends unknown[]>(fn: (...args: A) => Promise<void>) {
  const locked = useRef(false);
  const [busy, setBusy] = useState(false);

  const run = useCallback(async (...args: A) => {
    if (locked.current) return;
    locked.current = true;
    setBusy(true);
    try { await fn(...args); }
    finally { locked.current = false; setBusy(false); }
  }, [fn]);

  return { run, busy };
}
