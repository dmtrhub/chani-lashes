import { apiRequest } from "./client";
import type {
  AvailabilitySlot,
  CancelAppointmentRequest,
  CancellationPreview,
  CancellationResult,
  CreateAppointmentRequest,
  Appointment,
  Service,
} from "./types";

export const publicApi = {
  getServices: () => apiRequest<Service[]>("/api/services"),
  getAvailability: (serviceId: string, date: string) =>
    apiRequest<AvailabilitySlot[]>(`/api/availability?serviceId=${encodeURIComponent(serviceId)}&date=${encodeURIComponent(date)}`),
  createAppointment: (payload: CreateAppointmentRequest) =>
    apiRequest<Appointment>("/api/appointments", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  getCancellationPreview: (token: string) =>
    apiRequest<CancellationPreview>(`/api/appointments/cancel-preview?token=${encodeURIComponent(token)}`),
  cancelAppointment: (payload: CancelAppointmentRequest) =>
    apiRequest<CancellationResult>("/api/appointments/cancel", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
};
