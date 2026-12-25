import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DateRange } from './date-range';

describe('DateRange', () => {
  let fixture: ComponentFixture<DateRange>;
  let start: HTMLInputElement;
  let end: HTMLInputElement;

  beforeEach(async () => {
    fixture = TestBed.createComponent(DateRange);
    fixture.componentRef.setInput('from', '2027-01-01');
    fixture.componentRef.setInput('to', '2027-01-31');
    await fixture.whenStable();
    [start, end] = (fixture.nativeElement as HTMLElement).querySelectorAll('input');
  });

  it('shows the dates and follows their changes', async () => {
    expect([start.value, end.value]).toEqual(['2027-01-01', '2027-01-31']);

    fixture.componentRef.setInput('from', '');
    await fixture.whenStable();

    expect([start.value, end.value]).toEqual(['', '2027-01-31']);
  });

  it('does not write into a field that is being typed in', async () => {
    // A date without one of its parts: the value is empty, writing even an empty one erases the other parts
    start.value = '';
    const write = vi.spyOn(start, 'value', 'set');
    start.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(fixture.componentInstance.from()).toBe('');
    expect(write).not.toHaveBeenCalled();
  });

  it.each([
    ['2027-01-31', '2027-01-01', true],
    ['2027-01-01', '2027-01-01', false],
    ['', '2027-01-01', false],
    ['2027-01-31', '', false],
  ])('from "%s" to "%s": invalid is %s', (from, to, invalid) => {
    fixture.componentRef.setInput('from', from);
    fixture.componentRef.setInput('to', to);

    expect(fixture.componentInstance.invalid()).toBe(invalid);
  });
});
