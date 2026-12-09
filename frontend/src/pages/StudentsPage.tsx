import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getStudents } from '../api/endpoints';
import { Button, Empty, ErrorBanner, Loading, PageTitle } from '../components/ui';
import { useBranchStore } from '../store/branchStore';
import { getErrorMessage } from '../utils/errors';
import { formatTaka } from '../utils/format';

const PAGE_SIZE = 15;

export function StudentsPage() {
  const branchId = useBranchStore(s => s.branchId);
  const [input, setInput] = useState('');
  const [search, setSearch] = useState('');
  const [onlyThisBranch, setOnlyThisBranch] = useState(false);
  const [page, setPage] = useState(1);

  useEffect(() => {
    const t = setTimeout(() => { setSearch(input.trim()); setPage(1); }, 300);
    return () => clearTimeout(t);
  }, [input]);

  const filterBranch = onlyThisBranch ? branchId ?? undefined : undefined;
  const { data, isLoading, isFetching, error } = useQuery({
    queryKey: ['students', { search, filterBranch, page }],
    queryFn: () => getStudents({ search: search || undefined, branchId: filterBranch, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  });

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1;

  return (
    <>
      <PageTitle title="Students">
        <Link to="/enroll"><Button>Enroll student</Button></Link>
      </PageTitle>

      <div className="mb-4 flex flex-wrap items-center gap-4">
        <input className="input max-w-sm" placeholder="Search by name or mobile" value={input} onChange={e => setInput(e.target.value)} aria-label="Search students" />
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" checked={onlyThisBranch} onChange={e => { setOnlyThisBranch(e.target.checked); setPage(1); }} /> Only students enrolled at the selected branch
        </label>
        {isFetching && !isLoading && <span className="text-xs text-slate-500">Updating…</span>}
      </div>

      {isLoading ? <Loading /> : error ? <ErrorBanner message={getErrorMessage(error)} /> :
        !data?.items.length ? <Empty>{search ? 'No students match your search.' : 'No students yet. Enroll the first student to get started.'}</Empty> : (
          <div className="card overflow-x-auto p-0">
            <table className="w-full">
              <thead className="border-b bg-slate-50">
                <tr>
                  <th className="th">Student</th><th className="th">Mobile</th><th className="th">Program</th><th className="th">Branch</th>
                  <th className="th text-right">Payable</th><th className="th text-right">Paid</th><th className="th text-right">Due</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.items.map(s => (
                  <tr key={s.id} className="hover:bg-slate-50">
                    <td className="td font-medium"><Link className="text-brand hover:underline" to={`/students/${s.id}`}>{s.name}</Link></td>
                    <td className="td">{s.mobile}</td>
                    <td className="td">{s.programName}</td>
                    <td className="td">{s.branchName}</td>
                    <td className="td text-right">{formatTaka(s.totalPayable)}</td>
                    <td className="td text-right">{formatTaka(s.totalPaid)}</td>
                    <td className={`td text-right font-semibold ${s.due > 0 ? 'text-due' : 'text-brand'}`}>{s.due > 0 ? formatTaka(s.due) : 'Paid'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

      {data && data.total > PAGE_SIZE && (
        <div className="mt-4 flex items-center justify-between text-sm">
          <span className="text-slate-500">{data.total} students</span>
          <div className="flex items-center gap-2">
            <Button variant="secondary" disabled={page <= 1} onClick={() => setPage(p => p - 1)}>Previous</Button>
            <span>Page {page} of {totalPages}</span>
            <Button variant="secondary" disabled={page >= totalPages} onClick={() => setPage(p => p + 1)}>Next</Button>
          </div>
        </div>
      )}
    </>
  );
}
