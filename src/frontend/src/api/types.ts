export interface Service {
  id: string;
  name: string;
  slug: string;
  description: string;
  durationMinutes: number;
  bufferMinutes: number;
  priceRsd: number;
}

export interface AvailabilitySlot {
  startAtUtc: string;
  endAtUtc: string;
  localStartTime: string;
  localEndTime: string;
}

export interface CreateAppointmentRequest {
  serviceId: string;
  startAtUtc: string;
  clientFullName: string;
  clientPhone: string;
  clientEmail: string;
}

export interface Appointment {
  id: string;
  serviceId: string;
  serviceName: string;
  durationMinutes: number;
  bufferMinutes: number;
  priceRsd: number;
  clientFullName: string;
  clientPhone: string;
  clientEmail: string;
  startAtUtc: string;
  endAtUtc: string;
  localDate: string;
  localStartTime: string;
  localEndTime: string;
  status: AppointmentStatus;
  createdAtUtc: string;
}

export type AppointmentStatus = "Confirmed" | "Cancelled" | "Completed" | string;

export interface CancellationPreview {
  serviceName: string;
  localDate: string;
  localStartTime: string;
  localEndTime: string;
  startAtUtc: string;
  endAtUtc: string;
  status: AppointmentStatus;
  canCancel: boolean;
}

export interface CancellationResult {
  serviceName: string;
  localDate: string;
  localStartTime: string;
  localEndTime: string;
  status: AppointmentStatus;
}

export interface CancelAppointmentRequest {
  token: string;
}

export interface AdminSession {
  username: string;
}

export interface AdminAppointment {
  id: string;
  clientFullName: string;
  clientPhone: string;
  clientEmail: string;
  serviceId: string;
  serviceName: string;
  startAtUtc: string;
  endAtUtc: string;
  localDate: string;
  localStartTime: string;
  localEndTime: string;
  status: AppointmentStatus;
  internalComment: string | null;
}

export interface AdminService {
  id: string;
  name: string;
  description: string;
  durationMinutes: number;
  bufferMinutes: number;
  priceRsd: number;
  displayOrder: number;
  isActive: boolean;
}

export interface AdminServicePayload {
  name: string;
  description: string;
  durationMinutes: number;
  bufferMinutes: number;
  priceRsd: number;
  displayOrder: number;
  isActive: boolean;
}

export interface AvailabilityBlock {
  id: string;
  startAtUtc: string;
  endAtUtc: string;
  localDate: string;
  localStartTime: string;
  localEndTime: string;
  reason: string;
}

export interface AvailabilityBlockPayload {
  date: string;
  startTime: string | null;
  endTime: string | null;
  reason: string;
}

export interface AdminAvailabilityWindow {
  id: string;
  date: string;
  startTime: string;
  endTime: string;
  note: string | null;
}

export interface AdminAvailabilityWindowPayload {
  startTime: string;
  endTime: string;
  note: string | null;
  dates?: string[];
  fromDate?: string;
  toDate?: string;
  daysOfWeek?: number[];
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}
