export interface Branch { id: string; name: string; code: string }
export interface Course { id: string; name: string; currentFee: number }
export interface Program { id: string; name: string; courses: Course[] }

export interface StudentListItem {
  id: string; name: string; mobile: string; branchName: string; programName: string;
  totalPayable: number; totalPaid: number; due: number;
}
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number }

export interface StudentCourse { courseId: string; courseName: string; feeAtEnrollment: number }
export interface Reversal { reason: string; reversedAt: string }
export interface Payment {
  id: string; receiptNumber: string; branchId: string; branchName: string; amount: number;
  receivedAt: string; isReversed: boolean; reversal: Reversal | null;
}
export interface StudentDetails {
  id: string; name: string; mobile: string; branchId: string; branchName: string;
  programId: string; programName: string; discountPercent: number;
  totalFee: number; totalDiscount: number; totalPayable: number; totalPaid: number; due: number;
  createdAt: string; courses: StudentCourse[]; payments: Payment[];
}

export interface EnrollmentResult { studentId: string; totalFee: number; totalDiscount: number; totalPayable: number }
export interface PaymentResult { paymentId: string; receiptNumber: string; amount: number; receivedAt: string; newDue: number }
export interface ReversalResult { paymentId: string; receiptNumber: string; reversedAt: string; newDue: number }

export interface CollectionPayment { receiptNumber: string; studentName: string; amount: number; receivedAt: string }
export interface CollectionReversal {
  receiptNumber: string; studentName: string; amount: number; reversedAt: string; reason: string; originalReceivedAt: string;
}
export interface DailyCollection {
  branchId: string; branchName: string; date: string;
  totalCollected: number; paymentCount: number; totalReversed: number; reversalCount: number; netCollection: number;
  payments: CollectionPayment[]; reversals: CollectionReversal[];
}
