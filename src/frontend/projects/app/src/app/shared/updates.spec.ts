import { TestBed } from '@angular/core/testing';

import { injectUpdates, UPDATE_EVERY } from './updates';

describe('Updates', () => {
  let state: DocumentVisibilityState;
  const update = vi.fn<() => Promise<void>>();

  const turn = (next: DocumentVisibilityState) => {
    state = next;
    document.dispatchEvent(new Event('visibilitychange'));
  };
  const minute = () => vi.advanceTimersByTimeAsync(UPDATE_EVERY);

  beforeEach(() => {
    vi.useFakeTimers();
    state = 'visible';
    vi.spyOn(document, 'visibilityState', 'get').mockImplementation(() => state);
    update.mockReset().mockResolvedValue();
    TestBed.runInInjectionContext(() => {
      injectUpdates(update);
    });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.useRealTimers();
  });

  it('go once a minute', async () => {
    expect(update).not.toHaveBeenCalled();

    await minute();
    await minute();

    expect(update).toHaveBeenCalledTimes(2);
  });

  it('wait in a hidden tab and go at once on returning to it', async () => {
    turn('hidden');
    await minute();
    expect(update).not.toHaveBeenCalled();

    turn('visible');

    expect(update).toHaveBeenCalledOnce();
  });

  it('do not start while the previous one is going on', async () => {
    let finish: () => void = () => undefined;
    update.mockReturnValueOnce(new Promise((resolve) => (finish = resolve)));
    await minute();
    await minute();
    expect(update).toHaveBeenCalledOnce();

    finish();
    await minute();

    expect(update).toHaveBeenCalledTimes(2);
  });

  it('end together with the page', async () => {
    TestBed.resetTestingModule();

    await minute();

    expect(update).not.toHaveBeenCalled();
  });
});
