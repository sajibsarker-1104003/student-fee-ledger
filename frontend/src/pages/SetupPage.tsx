import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { createBranch, createProgram, getBranches, getPrograms, updateCourseFee } from '../api/endpoints';
import { Button, Empty, ErrorBanner, Loading, PageTitle, SuccessBanner } from '../components/ui';
import { useGuarded } from '../hooks/useGuarded';
import { getErrorMessage } from '../utils/errors';
import { formatTaka } from '../utils/format';
import type { Course } from '../types';

function BranchSection() {
  const qc = useQueryClient();
  const { data: branches, isLoading, error } = useQuery({ queryKey: ['branches'], queryFn: getBranches });
  const [name, setName] = useState('');
  const [code, setCode] = useState('');
  const [err, setErr] = useState<string | null>(null);
  const mutation = useMutation({ mutationFn: createBranch });

  const { run, busy } = useGuarded(async () => {
    setErr(null);
    try {
      await mutation.mutateAsync({ name, code });
      setName(''); setCode('');
      await qc.invalidateQueries({ queryKey: ['branches'] });
    } catch (e) { setErr(getErrorMessage(e)); }
  });

  return (
    <section className="card space-y-4">
      <h2 className="text-lg font-semibold">Branches</h2>
      <form className="grid gap-3 sm:grid-cols-[1fr_140px_auto] sm:items-end" onSubmit={(e) => { e.preventDefault(); void run(); }}>
        <div><label className="label">Branch name</label><input className="input" value={name} onChange={e => setName(e.target.value)} placeholder="Dhaka – Dhanmondi" /></div>
        <div><label className="label">Code</label><input className="input uppercase" value={code} onChange={e => setCode(e.target.value)} placeholder="DHK" maxLength={10} /></div>
        <Button type="submit" loading={busy}>Add branch</Button>
      </form>
      <ErrorBanner message={err} onDismiss={() => setErr(null)} />
      {isLoading ? <Loading /> : error ? <ErrorBanner message={getErrorMessage(error)} /> :
        !branches?.length ? <Empty>No branches yet. Add your first branch above.</Empty> : (
          <table className="w-full">
            <thead><tr><th className="th">Name</th><th className="th">Code</th></tr></thead>
            <tbody className="divide-y divide-slate-100">
              {branches.map(b => <tr key={b.id}><td className="td">{b.name}</td><td className="td font-medium">{b.code}</td></tr>)}
            </tbody>
          </table>
        )}
    </section>
  );
}

function CourseFeeRow({ course }: { course: Course }) {
  const qc = useQueryClient();
  const [fee, setFee] = useState(String(course.currentFee));
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const mutation = useMutation({ mutationFn: (f: number) => updateCourseFee(course.id, f) });

  // keep the input in sync with the saved fee (the row itself is NOT remounted, so the "Saved" message survives)
  useEffect(() => { setFee(String(course.currentFee)); }, [course.currentFee]);

  const { run, busy } = useGuarded(async () => {
    setMsg(null);
    const value = Number(fee);
    if (!Number.isInteger(value) || value <= 0) { setMsg({ ok: false, text: 'Enter a whole number greater than zero.' }); return; }
    try {
      await mutation.mutateAsync(value);
      await qc.invalidateQueries({ queryKey: ['programs'] });
      setMsg({ ok: true, text: 'Saved. Enrolled students are not affected.' });
    } catch (e) { setMsg({ ok: false, text: getErrorMessage(e) }); }
  });

  const changed = Number(fee) !== course.currentFee;
  return (
    <tr>
      <td className="td">{course.name}</td>
      <td className="td">{formatTaka(course.currentFee)}</td>
      <td className="td">
        <div className="flex items-center gap-2">
          <input type="number" min={1} step={1} className="input w-32" value={fee} onChange={e => setFee(e.target.value)} aria-label={`New fee for ${course.name}`} />
          <Button variant="secondary" onClick={() => void run()} loading={busy} disabled={!changed}>Update fee</Button>
        </div>
        {msg && <div className={`mt-1 text-xs ${msg.ok ? 'text-brand' : 'text-red-700'}`}>{msg.text}</div>}
      </td>
    </tr>
  );
}

function ProgramSection() {
  const qc = useQueryClient();
  const { data: programs, isLoading, error } = useQuery({ queryKey: ['programs'], queryFn: getPrograms });
  const [name, setName] = useState('');
  const [rows, setRows] = useState([{ name: '', fee: '' }]);
  const [err, setErr] = useState<string | null>(null);
  const [ok, setOk] = useState<string | null>(null);
  const mutation = useMutation({ mutationFn: createProgram });

  const setRow = (i: number, patch: Partial<{ name: string; fee: string }>) =>
    setRows(r => r.map((x, idx) => idx === i ? { ...x, ...patch } : x));

  const { run, busy } = useGuarded(async () => {
    setErr(null); setOk(null);
    const courses = rows.map(r => ({ name: r.name.trim(), fee: Number(r.fee) }));
    if (courses.some(c => !c.name || !Number.isInteger(c.fee) || c.fee <= 0)) {
      setErr('Every course needs a name and a fee that is a whole number greater than zero.'); return;
    }
    try {
      await mutation.mutateAsync({ name, courses });
      setName(''); setRows([{ name: '', fee: '' }]);
      setOk('Program created.');
      await qc.invalidateQueries({ queryKey: ['programs'] });
    } catch (e) { setErr(getErrorMessage(e)); }
  });

  return (
    <section className="card space-y-4">
      <h2 className="text-lg font-semibold">Programs and courses</h2>
      <form className="space-y-3" onSubmit={(e) => { e.preventDefault(); void run(); }}>
        <div><label className="label">Program name</label><input className="input" value={name} onChange={e => setName(e.target.value)} placeholder="Web Development – Spring 2027 Batch" /></div>
        <div className="space-y-2">
          <div className="label">Courses and fees (৳)</div>
          {rows.map((r, i) => (
            <div key={i} className="flex gap-2">
              <input className="input" placeholder="Course name, e.g. Frontend" value={r.name} onChange={e => setRow(i, { name: e.target.value })} aria-label={`Course ${i + 1} name`} />
              <input className="input w-36" type="number" min={1} step={1} placeholder="Fee" value={r.fee} onChange={e => setRow(i, { fee: e.target.value })} aria-label={`Course ${i + 1} fee`} />
              <Button type="button" variant="secondary" onClick={() => setRows(x => x.filter((_, idx) => idx !== i))} disabled={rows.length === 1} aria-label="Remove course">Remove</Button>
            </div>
          ))}
          <Button type="button" variant="secondary" onClick={() => setRows(r => [...r, { name: '', fee: '' }])}>Add another course</Button>
        </div>
        <Button type="submit" loading={busy}>Create program</Button>
      </form>
      <ErrorBanner message={err} onDismiss={() => setErr(null)} />
      {ok && <SuccessBanner>{ok}</SuccessBanner>}

      {isLoading ? <Loading /> : error ? <ErrorBanner message={getErrorMessage(error)} /> :
        !programs?.length ? <Empty>No programs yet. Create one above with its courses and fees.</Empty> : (
          <div className="space-y-5">
            {programs.map(p => (
              <div key={p.id}>
                <h3 className="mb-1 font-medium">{p.name}</h3>
                <table className="w-full">
                  <thead><tr><th className="th">Course</th><th className="th">Current fee</th><th className="th">Change fee</th></tr></thead>
                  <tbody className="divide-y divide-slate-100">{p.courses.map(c => <CourseFeeRow key={c.id} course={c} />)}</tbody>
                </table>
              </div>
            ))}
          </div>
        )}
    </section>
  );
}

export function SetupPage() {
  return (
    <>
      <PageTitle title="Setup" />
      <div className="space-y-6"><BranchSection /><ProgramSection /></div>
    </>
  );
}
