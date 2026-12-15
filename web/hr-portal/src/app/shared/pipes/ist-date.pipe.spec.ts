import { IstDatePipe, IstTimePipe } from './ist-date.pipe';

describe('IstDatePipe and IstTimePipe (TC-UI-02, FR-UI-04)', () => {
  const datePipe = new IstDatePipe();
  const timePipe = new IstTimePipe();

  it('Should_FormatDateAsDDMMYYYYInIST_When_UtcCrossesMidnight', () => {
    // 2026-12-04T20:00:00Z = 2026-12-05 01:30 AM IST
    expect(datePipe.transform('2026-12-04T20:00:00Z')).toBe('05-12-2026');
    expect(datePipe.transform('2026-12-04')).toBe('04-12-2026');
    expect(datePipe.transform(null)).toBe('');
  });

  it('Should_FormatTimeAs12HourIST_When_IsoUtcProvided', () => {
    // 2026-12-04T05:30:00Z = 11:00 AM IST
    expect(timePipe.transform('2026-12-04T05:30:00Z')).toBe('11:00 AM IST');
    // 2026-12-04T09:15:00Z = 02:45 PM IST
    expect(timePipe.transform('2026-12-04T09:15:00Z')).toBe('02:45 PM IST');
  });
});
