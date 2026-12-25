import { TestBed } from '@angular/core/testing';

import { TimeZoneSelect } from './time-zone-select';

describe('TimeZoneSelect', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('does not build the list again when another zone is chosen', async () => {
    const fixture = TestBed.createComponent(TimeZoneSelect);
    fixture.componentRef.setInput('value', 'Europe/Moscow');
    await fixture.whenStable();
    const format = vi.spyOn(Intl.DateTimeFormat.prototype, 'formatToParts');

    fixture.componentRef.setInput('value', 'Asia/Yekaterinburg');
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Екатеринбург');
    expect(format).not.toHaveBeenCalled();
  });
});
