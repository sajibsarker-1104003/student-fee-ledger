import { useEffect } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { getBranches } from '../api/endpoints';
import { useBranchStore } from '../store/branchStore';

function BranchSelector() {
  const { branchId, setBranchId } = useBranchStore();
  const { data: branches, isLoading, isError } = useQuery({ queryKey: ['branches'], queryFn: getBranches });

  // keep the selection valid: default to first branch, reset if the stored one no longer exists
  useEffect(() => {
    if (!branches) return;
    if (branches.length === 0) { if (branchId) setBranchId(null); return; }
    if (!branchId || !branches.some(b => b.id === branchId)) setBranchId(branches[0].id);
  }, [branches, branchId, setBranchId]);

  return (
    <label className="flex items-center gap-2 text-sm">
      <span className="text-white/80">Branch</span>
      <select
        className="rounded border-0 bg-white px-3 py-1.5 text-sm text-ink focus:outline-none focus:ring-2 focus:ring-white/60"
        value={branchId ?? ''}
        onChange={(e) => setBranchId(e.target.value || null)}
        disabled={isLoading || !branches?.length}
        aria-label="Select branch"
      >
        {isLoading && <option>Loading…</option>}
        {isError && <option>Could not load branches</option>}
        {branches && branches.length === 0 && <option value="">No branches yet</option>}
        {branches?.map(b => <option key={b.id} value={b.id}>{b.name} ({b.code})</option>)}
      </select>
    </label>
  );
}

const nav = [
  { to: '/students', label: 'Students' },
  { to: '/enroll', label: 'Enroll student' },
  { to: '/reports', label: 'Daily collection' },
  { to: '/setup', label: 'Setup' },
];

export function Layout() {
  return (
    <div className="min-h-screen">
      <header className="bg-brand text-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-3 px-4 py-3">
          <div className="text-lg font-semibold">Student Fee &amp; Due Ledger</div>
          <BranchSelector />
        </div>
        <nav className="mx-auto flex max-w-6xl gap-1 px-4">
          {nav.map(n => (
            <NavLink
              key={n.to}
              to={n.to}
              className={({ isActive }) =>
                `rounded-t px-4 py-2 text-sm ${isActive ? 'bg-paper text-ink font-medium' : 'text-white/85 hover:bg-white/10'}`}
            >
              {n.label}
            </NavLink>
          ))}
        </nav>
      </header>
      <main className="mx-auto max-w-6xl px-4 py-6">
        <Outlet />
      </main>
      <footer className="mx-auto max-w-6xl px-4 pb-8 text-xs text-slate-500">All dates and times are shown in Asia/Dhaka.</footer>
    </div>
  );
}
