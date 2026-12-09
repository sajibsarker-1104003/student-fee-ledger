import { useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { enrollStudent, getBranches, getPrograms } from '../api/endpoints';
import { Button, Empty, ErrorBanner, Loading, PageTitle } from '../components/ui';
import { useGuarded } from '../hooks/useGuarded';
import { useBranchStore } from '../store/branchStore';
import { getErrorMessage } from '../utils/errors';
import { formatTaka, previewDiscount } from '../utils/format';

export function EnrollPage() {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const branchId = useBranchStore(s => s.branchId);
  const { data: branches } = useQuery({ queryKey: ['branches'], queryFn: getBranches });
  const { data: programs, isLoading, error } = useQuery({ queryKey: ['programs'], queryFn: getPrograms });

  const [programId, setProgramId] = useState('');
  const [selected, setSelected] = useState<string[]>([]);
  const [name, setName] = useState('');
  const [mobile, setMobile] = useState('');
  const [discount, setDiscount] = useState('0');
  const [err, setErr] = useState<string | null>(null);
  const mutation = useMutation({ mutationFn: enrollStudent });

  const program = programs?.find(p => p.id === programId);
  const branch = branches?.find(b => b.id === branchId);

  const preview = useMemo(() => {
    const total = (program?.courses ?? []).filter(c => selected.includes(c.id)).reduce((s, c) => s + c.currentFee, 0);
    const pct = Number(discount);
    const valid = Number.isFinite(pct) && pct >= 0 && pct <= 100;
    const disc = valid ? previewDiscount(total, pct) : 0;
    return { total, disc, payable: total - disc, valid };
  }, [program, selected, discount]);

  const toggle = (id: string) => setSelected(s => s.includes(id) ? s.filter(x => x !== id) : [...s, id]);

  const { run, busy } = useGuarded(async () => {
    setErr(null);
    if (!branchId) { setErr('Select a branch from the dropdown at the top first.'); return; }
    if (!programId) { setErr('Choose a program.'); return; }
    if (selected.length === 0) { setErr('Select at least one course.'); return; }
    if (!preview.valid) { setErr('Discount must be between 0 and 100.'); return; }
    try {
      const res = await mutation.mutateAsync({
        name, mobile, branchId, programId, courseIds: selected, discountPercent: Number(discount),
      });
      await qc.invalidateQueries({ queryKey: ['students'] });
      navigate(`/students/${res.studentId}`);
    } catch (e) { setErr(getErrorMessage(e)); }
  });

  if (isLoading) return <Loading />;
  if (error) return <ErrorBanner message={getErrorMessage(error)} />;
  if (!programs?.length) return <Empty>Create a program with courses in <Link className="text-brand underline" to="/setup">Setup</Link> before enrolling students.</Empty>;

  return (
    <>
      <PageTitle title="Enroll a student" />
      <form noValidate className="grid gap-6 lg:grid-cols-[1fr_320px]" onSubmit={(e) => { e.preventDefault(); void run(); }}>
        <div className="card space-y-4">
          <div className="rounded bg-brand-soft px-3 py-2 text-sm">
            Enrolling at branch: <strong>{branch ? `${branch.name} (${branch.code})` : 'none selected'}</strong>
          </div>
          <div className="grid gap-4 sm:grid-cols-2">
            <div><label className="label">Student name</label><input className="input" value={name} onChange={e => setName(e.target.value)} /></div>
            <div><label className="label">Mobile</label><input className="input" inputMode="tel" placeholder="01712345678" value={mobile} onChange={e => setMobile(e.target.value)} /></div>
          </div>
          <div>
            <label className="label">Program</label>
            <select className="input" value={programId} onChange={e => { setProgramId(e.target.value); setSelected([]); }}>
              <option value="">Choose a program…</option>
              {programs.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </div>
          {program && (
            <fieldset>
              <legend className="label">Courses</legend>
              <div className="space-y-2">
                {program.courses.map(c => (
                  <label key={c.id} className="flex cursor-pointer items-center justify-between rounded border border-slate-200 px-3 py-2 text-sm hover:bg-slate-50">
                    <span className="flex items-center gap-2">
                      <input type="checkbox" checked={selected.includes(c.id)} onChange={() => toggle(c.id)} /> {c.name}
                    </span>
                    <span>{formatTaka(c.currentFee)}</span>
                  </label>
                ))}
              </div>
            </fieldset>
          )}
          <div className="max-w-[200px]">
            <label className="label">Discount (%)</label>
            <input className="input" type="number" min={0} max={100} step="0.01" value={discount} onChange={e => setDiscount(e.target.value)} />
          </div>
          <ErrorBanner message={err} onDismiss={() => setErr(null)} />
          <Button type="submit" loading={busy}>Enroll student</Button>
        </div>

        <aside className="card h-fit space-y-2 text-sm">
          <h2 className="font-semibold">Fee preview</h2>
          <div className="flex justify-between"><span>Total fee</span><span>{formatTaka(preview.total)}</span></div>
          <div className="flex justify-between"><span>Discount</span><span>− {formatTaka(preview.disc)}</span></div>
          <div className="flex justify-between border-t pt-2 text-base font-semibold"><span>Payable</span><span>{formatTaka(preview.payable)}</span></div>
          <p className="pt-2 text-xs text-slate-500">Fees are locked when you enrol. Later fee changes will not change this amount. The server calculates the final figures.</p>
        </aside>
      </form>
    </>
  );
}
