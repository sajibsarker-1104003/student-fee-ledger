import { Navigate, Route, Routes } from 'react-router-dom';
import { Layout } from './components/Layout';
import { StudentsPage } from './pages/StudentsPage';
import { StudentDetailsPage } from './pages/StudentDetailsPage';
import { EnrollPage } from './pages/EnrollPage';
import { ReportsPage } from './pages/ReportsPage';
import { SetupPage } from './pages/SetupPage';
import { Empty } from './components/ui';

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Navigate to="/students" replace />} />
        <Route path="/students" element={<StudentsPage />} />
        <Route path="/students/:id" element={<StudentDetailsPage />} />
        <Route path="/enroll" element={<EnrollPage />} />
        <Route path="/reports" element={<ReportsPage />} />
        <Route path="/setup" element={<SetupPage />} />
        <Route path="*" element={<Empty>This page does not exist.</Empty>} />
      </Route>
    </Routes>
  );
}
