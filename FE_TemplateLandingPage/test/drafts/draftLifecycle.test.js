import { expect, it, vi } from 'vitest';
import { flushActiveDraft, registerDraftFlush } from '../../src/utils/draftLifecycle';

it('keeps the newest draft registered when an older editor unmounts', async () => {
  const previous = vi.fn();
  const current = vi.fn().mockResolvedValue(undefined);
  const unmountPrevious = registerDraftFlush(previous);
  const unmountCurrent = registerDraftFlush(current);
  try {
    unmountPrevious();
    await flushActiveDraft();
    expect(previous).toHaveBeenCalledTimes(0);
    expect(current).toHaveBeenCalledTimes(1);
    unmountCurrent();
    await flushActiveDraft();
    expect(current).toHaveBeenCalledTimes(1);
  } finally {
    unmountCurrent();
  }
});
