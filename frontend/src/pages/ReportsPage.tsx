import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { getDailyCollection } from '../api/endpoints';
import { Empty, ErrorBanner, Loading, PageTitle, Stat } from '../components/ui';
import { useBranchStore } from '../store/branchStore';
import { getErrorMessage } from '../utils/errors';
import { formatDhaka, formatTaka, todayDhaka } from '../utils/format';

export function ReportsPage() {
  const branchId = useBranchStore(s => s.branchId);
  const [date, setDate] = useState(todayDhaka());

  const { data, isLoading, error } = useQuery({
    queryKey: ['collection', branchId, date],
    queryFn: () => getDailyCollection(branchId!, date),
    enabled: !!branchId && !!date,
  });

  return (
    <>
      <PageTitle title="Daily collection">
        <div className="flex items-center gap-2">
          <label className="text-sm" htmlFor="report-date">Date (Dhaka)</label>
          <input id="report-date" type="date" className="input w-44" value={date} max={todayDhaka()} onChange={e => setDate(e.target.value)} />
        </div>
      </PageTitle>

      {!branchId ? <Empty>Select a branch from the dropdown at the top to see its collection.</Empty> :
        isLoading ? <Loading /> : error ? <ErrorBanner message={getErrorMessage(error)} /> : data && (
          <div className="space-y-6">
            <p className="text-sm text-slate-600">{data.branchName} · {data.date}</p>
            <div className="grid gap-4 sm:grid-cols-3">
              <Stat label={`Collected (${data.paymentCount})`} value={formatTaka(data.totalCollected)} />
              <Stat label={`Reversed today (${data.reversalCount})`} value={`− ${formatTaka(data.totalReversed)}`} tone={data.totalReversed > 0 ? 'due' : undefined} />
              <Stat label="Net cash for the day" value={formatTaka(data.netCollection)} tone="ok" />
            </div>

            <section className="card overflow-x-auto">
              <h2 className="mb-2 text-lg font-semibold">Payments received on this day</h2>
              {data.payments.length === 0 ? <Empty>No payments were received on this day.</Empty> : (
                <table className="w-full">
                  <thead><tr><th className="th">Receipt</th><th className="th">Student</th><th className="th">Time</th><th className="th text-right">Amount</th></tr></thead>
                  <tbody className="divide-y divide-slate-100">
                    {data.payments.map(p => (
                      <tr key={p.receiptNumber}><td className="td font-medium">{p.receiptNumber}</td><td className="td">{p.studentName}</td><td className="td">{formatDhaka(p.receivedAt)}</td><td className="td text-right">{formatTaka(p.amount)}</td></tr>
                    ))}
                  </tbody>
                </table>
              )}
            </section>

            <section className="card overflow-x-auto">
              <h2 className="mb-2 text-lg font-semibold">Reversals made on this day</h2>
              {data.reversals.length === 0 ? <Empty>No reversals were made on this day.</Empty> : (
                <table className="w-full">
                  <thead><tr><th className="th">Receipt</th><th className="th">Student</th><th className="th">Originally received</th><th className="th">Reversed</th><th className="th">Reason</th><th className="th text-right">Amount</th></tr></thead>
                  <tbody className="divide-y divide-slate-100">
                    {data.reversals.map(r => (
                      <tr key={r.receiptNumber}><td className="td font-medium">{r.receiptNumber}</td><td className="td">{r.studentName}</td><td className="td">{formatDhaka(r.originalReceivedAt)}</td><td className="td">{formatDhaka(r.reversedAt)}</td><td className="td">{r.reason}</td><td className="td text-right">− {formatTaka(r.amount)}</td></tr>
                    ))}
                  </tbody>
                </table>
              )}
            </section>
          </div>
        )}
    </>
  );
}
