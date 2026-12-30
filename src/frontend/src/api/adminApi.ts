import { apiRequest } from "./client";
import type {
  AdminAppointment,
  AdminAvailabilityWindow,
  AdminAvailabilityWindowPayload,
  AdminService,
  AdminServicePayload,
  AppointmentStatus,
  AvailabilityBlock,
  AvailabilityBlockPayload,
} from "./types";

export const adminApi = {
  getAppointments: (from: string, to: string, status: string) => {
    const params = new URLSearchParams({ from, to });
    if (status) params.set("status", status);
    return apiRequest<AdminAppointment[]>(`/api/admin/appointments?${params.toString()}`);
  },
  updateAppointmentStatus: (id: string, status: AppointmentStatus, internalComment: string) =>
    apiRequest<Pick<AdminAppointment, "id" | "status" | "internalComment">>(`/api/admin/appointments/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status, internalComment }),
    }),
  getServices: () => apiRequest<AdminService[]>("/api/admin/services"),
  createService: (payload: AdminServicePayload) =>
    apiRequest<AdminService>("/api/admin/services", { method: "POST", body: JSON.stringify(payload) }),
  updateService: (id: string, payload: AdminServicePayload) =>
    apiRequest<AdminService>(`/api/admin/services/${id}`, { method: "PUT", body: JSON.stringify(payload) }),
  setServiceActive: (id: string, isActive: boolean) =>
    apiRequest<AdminService>(`/api/admin/services/${id}/active`, {
      method: "PATCH",
      body: JSON.stringify({ isActive }),
    }),
  getAvailabilityBlocks: () => apiRequest<AvailabilityBlock[]>("/api/admin/availability-blocks"),
  createAvailabilityBlock: (payload: AvailabilityBlockPayload) =>
    apiRequest<AvailabilityBlock>("/api/admin/availability-blocks", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  deleteAvailabilityBlock: (id: string) =>
    apiRequest<void>(`/api/admin/availability-blocks/${id}`, { method: "DELETE" }),
  getAvailabilityWindows: (from: string, to: string) => {
    const params = new URLSearchParams({ from, to });
    return apiRequest<AdminAvailabilityWindow[]>(`/api/admin/availability-windows?${params.toString()}`);
  },
  createAvailabilityWindows: (payload: AdminAvailabilityWindowPayload) =>
    apiRequest<AdminAvailabilityWindow[]>("/api/admin/availability-windows", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  deleteAvailabilityWindow: (id: string) =>
    apiRequest<void>(`/api/admin/availability-windows/${id}`, { method: "DELETE" }),
};
