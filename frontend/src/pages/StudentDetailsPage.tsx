import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { getBranches, getStudent, reversePayment, takePayment } from '../api/endpoints';
import { Button, Empty, ErrorBanner, Loading, Modal, PageTitle, Stat, SuccessBanner } from '../components/ui';
import { useGuarded } from '../hooks/useGuarded';
import { useBranchStore } from '../store/branchStore';
import { getErrorMessage } from '../utils/errors';
import { dhakaInputToIso, formatDhaka, formatTaka, nowDhakaInput } from '../utils/format';
import type { Payment, StudentDetails } from '../types';

function PaymentForm({ student }: { student: StudentDetails }) {
  const qc = useQueryClient();
  const branchId = useBranchStore(s => s.branchId);
  const { data: branches } = useQuery({ queryKey: ['branches'], queryFn: getBranches });
  const branch = branches?.find(b => b.id === branchId);

  const [amount, setAmount] = useState('');
  const [receivedAt, setReceivedAt] = useState('');
  const [err, setErr] = useState<string | null>(null);
  const [ok, setOk] = useState<string | null>(null);
  const mutation = useMutation({ mutationFn: (v: { amount: number; receivedAt?: string }) =>
    takePayment(student.id, { branchId: branchId!, ...v }) });

  const { run, busy } = useGuarded(async () => {
    setErr(null); setOk(null);
    if (!branchId) { setErr('Select a branch from the dropdown at the top first.'); return; }
    const value = Number(amount);
    if (!Number.isInteger(value) || value <= 0) { setErr('Enter the amount as a whole number greater than zero.'); return; }
    if (value > student.due) { setErr(`The amount is more than the outstanding due of ${formatTaka(student.due)}.`); return; }
    try {
      const res = await mutation.mutateAsync({
        amount: value, receivedAt: receivedAt ? dhakaInputToIso(receivedAt) : undefined,
      });
      setOk(`Payment of ${formatTaka(res.amount)} received. Receipt ${res.receiptNumber}. Remaining due: ${formatTaka(res.newDue)}.`);
      setAmount(''); setReceivedAt('');
    } catch (e) { setErr(getErrorMessage(e)); }
    finally {
      // always refresh: on a 422/409 the due may have changed because of another cashier
      await qc.invalidateQueries({ queryKey: ['student', student.id] });
      await qc.invalidateQueries({ queryKey: ['students'] });
      await qc.invalidateQueries({ queryKey: ['collection'] });
    }
  });

  return (
    <section className="card space-y-3">
      <h2 className="text-lg font-semibold">Take payment</h2>
      {student.due <= 0 ? <SuccessBanner>Fully paid. Nothing is due.</SuccessBanner> : (
        <form noValidate className="space-y-3" onSubmit={(e) => { e.preventDefault(); void run(); }}>
          <div className="text-sm text-slate-600">Collecting at <strong>{branch ? `${branch.name} (${branch.code})` : 'no branch selected'}</strong></div>
          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="label">Amount (৳)</label>
              <div className="flex gap-2">
                <input className="input" type="number" min={1} max={student.due} step={1} value={amount} onChange={e => setAmount(e.target.value)} />
                <Button type="button" variant="secondary" onClick={() => setAmount(String(student.due))}>Full due</Button>
              </div>
            </div>
            <div>
              <label className="label">Received at (optional)</label>
              <input className="input" type="datetime-local" max={nowDhakaInput()} value={receivedAt} onChange={e => setReceivedAt(e.target.value)} />
              <div className="mt-1 text-xs text-slate-500">Dhaka time. Leave empty for now. Cannot be in the future.</div>
            </div>
          </div>
          <ErrorBanner message={err} onDismiss={() => setErr(null)} />
          <Button type="submit" loading={busy}>Collect payment</Button>
        </form>
      )}
      {ok && <SuccessBanner>{ok}</SuccessBanner>}
    </section>
  );
}

function ReverseModal({ payment, studentId, onClose }: { payment: Payment; studentId: string; onClose: () => void }) {
  const qc = useQueryClient();
  const [reason, setReason] = useState('');
  const [err, setErr] = useState<string | null>(null);
  const mutation = useMutation({ mutationFn: (r: string) => reversePayment(payment.id, r) });

  const { run, busy } = useGuarded(async () => {
    setErr(null);
    if (!reason.trim()) { setErr('Enter a reason for the reversal.'); return; }
    try {
      await mutation.mutateAsync(reason.trim());
      await qc.invalidateQueries({ queryKey: ['student', studentId] });
      await qc.invalidateQueries({ queryKey: ['students'] });
      await qc.invalidateQueries({ queryKey: ['collection'] });
      onClose();
    } catch (e) {
      setErr(getErrorMessage(e));
      await qc.invalidateQueries({ queryKey: ['student', studentId] });
    }
  });

  return (
    <Modal title={`Reverse receipt ${payment.receiptNumber}`} onClose={busy ? () => {} : onClose}>
      <form noValidate className="space-y-3" onSubmit={(e) => { e.preventDefault(); void run(); }}>
        <p className="text-sm text-slate-600">
          This reverses a payment of <strong>{formatTaka(payment.amount)}</strong>. The receipt number stays on record and cannot be reused. A payment can be reversed only once.
        </p>
        <div>
          <label className="label">Reason</label>
          <textarea className="input" rows={3} maxLength={500} value={reason} onChange={e => setReason(e.target.value)} autoFocus />
        </div>
        <ErrorBanner message={err} />
        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={onClose} disabled={busy}>Cancel</Button>
          <Button type="submit" variant="danger" loading={busy}>Reverse payment</Button>
        </div>
      </form>
    </Modal>
  );
}

export function StudentDetailsPage() {
  const { id = '' } = useParams();
  const [toReverse, setToReverse] = useState<Payment | null>(null);
  const { data: s, isLoading, error } = useQuery({ queryKey: ['student', id], queryFn: () => getStudent(id) });

  if (isLoading) return <Loading />;
  if (error) return <div className="space-y-3"><ErrorBanner message={getErrorMessage(error)} /><Link className="text-brand underline" to="/students">Back to students</Link></div>;
  if (!s) return <Empty>Student not found.</Empty>;

  return (
    <>
      <PageTitle title={s.name}>
        <Link className="text-sm text-brand hover:underline" to="/students">← All students</Link>
      </PageTitle>
      <p className="-mt-3 mb-5 text-sm text-slate-600">
        {s.mobile} · {s.programName} · enrolled at {s.branchName} on {formatDhaka(s.createdAt)}
      </p>

      <div className="mb-6 grid gap-4 sm:grid-cols-4">
        <Stat label="Total fee" value={formatTaka(s.totalFee)} />
        <Stat label={`Discount (${s.discountPercent}%)`} value={`− ${formatTaka(s.totalDiscount)}`} />
        <Stat label="Paid" value={formatTaka(s.totalPaid)} tone="ok" />
        <Stat label="Due" value={formatTaka(s.due)} tone={s.due > 0 ? 'due' : 'ok'} />
      </div>

      <div className="space-y-6">
        <PaymentForm student={s} />

        <section className="card">
          <h2 className="mb-2 text-lg font-semibold">Courses (fees locked at enrollment)</h2>
          <table className="w-full">
            <thead><tr><th className="th">Course</th><th className="th text-right">Fee</th></tr></thead>
            <tbody className="divide-y divide-slate-100">
              {s.courses.map(c => <tr key={c.courseId}><td className="td">{c.courseName}</td><td className="td text-right">{formatTaka(c.feeAtEnrollment)}</td></tr>)}
              <tr className="font-semibold"><td className="td">Payable after discount</td><td className="td text-right">{formatTaka(s.totalPayable)}</td></tr>
            </tbody>
          </table>
        </section>

        <section className="card overflow-x-auto">
          <h2 className="mb-2 text-lg font-semibold">Payment history</h2>
          {s.payments.length === 0 ? <Empty>No payments yet.</Empty> : (
            <table className="w-full">
              <thead><tr>
                <th className="th">Receipt</th><th className="th">Received</th><th className="th">Branch</th>
                <th className="th text-right">Amount</th><th className="th">Status</th><th className="th"></th>
              </tr></thead>
              <tbody className="divide-y divide-slate-100">
                {s.payments.map(p => (
                  <tr key={p.id} className={p.isReversed ? 'bg-slate-50 text-slate-500' : ''}>
                    <td className="td font-medium">{p.receiptNumber}</td>
                    <td className="td">{formatDhaka(p.receivedAt)}</td>
                    <td className="td">{p.branchName}</td>
                    <td className={`td text-right ${p.isReversed ? 'line-through' : ''}`}>{formatTaka(p.amount)}</td>
                    <td className="td">
                      {p.isReversed && p.reversal
                        ? <span>Reversed {formatDhaka(p.reversal.reversedAt)}<br /><span className="text-xs">Reason: {p.reversal.reason}</span></span>
                        : 'Received'}
                    </td>
                    <td className="td text-right">
                      {!p.isReversed && <Button variant="secondary" onClick={() => setToReverse(p)}>Reverse</Button>}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      </div>

      {toReverse && <ReverseModal payment={toReverse} studentId={s.id} onClose={() => setToReverse(null)} />}
    </>
  );
}
