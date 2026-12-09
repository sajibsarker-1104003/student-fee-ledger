const TZ = 'Asia/Dhaka';

export const formatTaka = (n: number) => `৳${n.toLocaleString('en-IN')}`;

const dateTimeFmt = new Intl.DateTimeFormat('en-GB', {
  timeZone: TZ, day: '2-digit', month: 'short', year: 'numeric',
  hour: '2-digit', minute: '2-digit', hour12: true,
});
export const formatDhaka = (iso: string) => dateTimeFmt.format(new Date(iso));

function dhakaParts(d: Date) {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: TZ, year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
  }).formatToParts(d);
  const get = (t: string) => parts.find(p => p.type === t)!.value;
  return { y: get('year'), m: get('month'), d: get('day'), h: get('hour'), mi: get('minute') };
}

/** YYYY-MM-DD for "today" in Asia/Dhaka */
export const todayDhaka = () => { const p = dhakaParts(new Date()); return `${p.y}-${p.m}-${p.d}`; };
/** YYYY-MM-DDTHH:mm (Dhaka wall-clock) for <input type="datetime-local"> */
export const nowDhakaInput = () => { const p = dhakaParts(new Date()); return `${p.y}-${p.m}-${p.d}T${p.h}:${p.mi}`; };
/** datetime-local value (interpreted as Dhaka time) -> ISO string in UTC */
export const dhakaInputToIso = (v: string) => new Date(`${v}:00+06:00`).toISOString();

/** Same rule as the backend: Round(fee * pct / 100, half away from zero). Preview only. */
export function previewDiscount(totalFee: number, percent: number): number {
  const p100 = Math.round(percent * 100);
  return Math.floor((totalFee * p100 + 5000) / 10000);
}
