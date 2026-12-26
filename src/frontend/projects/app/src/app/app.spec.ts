import { TestBed } from '@angular/core/testing';

import { App } from './app';
import { Session } from './core/auth/session';

describe('App', () => {
  it('renders the router outlet', async () => {
    const load = vi.fn().mockResolvedValue(null);
    TestBed.overrideProvider(Session, { useValue: { load } });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('router-outlet')).not.toBeNull();
    expect(load).toHaveBeenCalledOnce();
  });
});
