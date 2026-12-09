import { api } from './client';
import type {
  Branch, Program, Course, Paged, StudentListItem, StudentDetails, EnrollmentResult,
  PaymentResult, ReversalResult, DailyCollection,
} from '../types';

export const getBranches = () => api.get<Branch[]>('/branches').then(r => r.data);
export const createBranch = (body: { name: string; code: string }) => api.post<Branch>('/branches', body).then(r => r.data);

export const getPrograms = () => api.get<Program[]>('/programs').then(r => r.data);
export const createProgram = (body: { name: string; courses: { name: string; fee: number }[] }) =>
  api.post<Program>('/programs', body).then(r => r.data);
export const updateCourseFee = (id: string, fee: number) => api.patch<Course>(`/courses/${id}`, { fee }).then(r => r.data);

export const enrollStudent = (body: {
  name: string; mobile: string; branchId: string; programId: string; courseIds: string[]; discountPercent: number;
}) => api.post<EnrollmentResult>('/students', body).then(r => r.data);

export const getStudents = (params: { search?: string; branchId?: string; page: number; pageSize: number }) =>
  api.get<Paged<StudentListItem>>('/students', { params }).then(r => r.data);
export const getStudent = (id: string) => api.get<StudentDetails>(`/students/${id}`).then(r => r.data);

export const takePayment = (studentId: string, body: { branchId: string; amount: number; receivedAt?: string }) =>
  api.post<PaymentResult>(`/students/${studentId}/payments`, body).then(r => r.data);
export const reversePayment = (paymentId: string, reason: string) =>
  api.post<ReversalResult>(`/payments/${paymentId}/reversal`, { reason }).then(r => r.data);

export const getDailyCollection = (branchId: string, date: string) =>
  api.get<DailyCollection>(`/branches/${branchId}/collections`, { params: { date } }).then(r => r.data);
