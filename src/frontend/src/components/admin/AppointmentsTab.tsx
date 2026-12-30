import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { adminApi } from "../../api/adminApi";
import type { AdminAppointment } from "../../api/types";
import { AdminState, appointmentStatusLabel, dateOffsetString, formatDateLabel, todayString } from "./AdminUtils";

export function AppointmentsTab() {
  const queryClient = useQueryClient();
  const [from, setFrom] = useState(todayString());
  const [to, setTo] = useState(dateOffsetString(30));
  const [status, setStatus] = useState("");
  const appointments = useQuery({
    queryKey: ["admin-appointments", from, to, status],
    queryFn: () => adminApi.getAppointments(from, to, status),
    enabled: Boolean(from && to),
  });
  const updateStatus = useMutation({
    mutationFn: ({ appointment, nextStatus, comment }: { appointment: AdminAppointment; nextStatus: string; comment: string }) =>
      adminApi.updateAppointmentStatus(appointment.id, nextStatus, comment),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["admin-appointments"] });
      void queryClient.invalidateQueries({ queryKey: ["availability"] });
    },
  });

  return (
    <section className="admin-panel">
      <div className="admin-section-heading"><div><p className="eyebrow">RASPORED STUDIJA</p><h2>Termini</h2></div></div>
      <div className="admin-filters">
        <label>Od datuma<input type="date" value={from} onChange={(event) => setFrom(event.target.value)} /></label>
        <label>Do datuma<input type="date" value={to} onChange={(event) => setTo(event.target.value)} /></label>
        <label>Status
          <select value={status} onChange={(event) => setStatus(event.target.value)}>
            <option value="">Svi statusi</option>
            <option value="Confirmed">Potvrđen</option>
            <option value="Completed">Završen</option>
            <option value="Cancelled">Otkazan</option>
          </select>
        </label>
      </div>
      {appointments.isPending && <AdminState>Učitavamo termine...</AdminState>}
      {appointments.isError && <AdminState error>{appointments.error.message}</AdminState>}
      {appointments.data?.length === 0 && <AdminState>Nema termina za izabrani period.</AdminState>}
      {appointments.data && appointments.data.length > 0 && (
        <div className="admin-card-list">
          {appointments.data.map((appointment) => (
            <AppointmentCard
              key={appointment.id}
              appointment={appointment}
              isSaving={updateStatus.isPending}
              onUpdate={(nextStatus, comment) => updateStatus.mutate({ appointment, nextStatus, comment })}
            />
          ))}
        </div>
      )}
      {updateStatus.isError && <p className="admin-error" role="alert">{updateStatus.error.message}</p>}
    </section>
  );
}

function AppointmentCard({ appointment, isSaving, onUpdate }: {
  appointment: AdminAppointment;
  isSaving: boolean;
  onUpdate: (nextStatus: string, comment: string) => void;
}) {
  const [comment, setComment] = useState(appointment.internalComment ?? "");

  return (
    <article className="admin-appointment-card">
      <div className="appointment-card-main">
        <div>
          <span className={`admin-status status-${appointment.status.toLowerCase()}`}>{appointmentStatusLabel(appointment.status)}</span>
          <h3>{appointment.clientFullName}</h3>
          <p>{appointment.serviceName} · {formatDateLabel(appointment.localDate)} · {appointment.localStartTime}–{appointment.localEndTime}</p>
        </div>
        <div className="appointment-contact"><a href={`tel:${appointment.clientPhone}`}>{appointment.clientPhone}</a><a href={`mailto:${appointment.clientEmail}`}>{appointment.clientEmail}</a></div>
      </div>
      <label className="appointment-comment-field">Interna beleška<textarea value={comment} onChange={(event) => setComment(event.target.value)} maxLength={1000} rows={2} /></label>
      <div className="appointment-actions">
        <button type="button" className="admin-action-button" disabled={isSaving} onClick={() => onUpdate(appointment.status, comment)}>Sačuvaj belešku</button>
        {appointment.status === "Confirmed" && (
          <>
            <button type="button" className="admin-action-button" disabled={isSaving} onClick={() => onUpdate("Completed", comment)}>Završi</button>
            <button type="button" className="admin-action-button danger" disabled={isSaving} onClick={() => {
              if (window.confirm("Da li sigurno želite da otkažete ovaj termin?")) onUpdate("Cancelled", comment);
            }}>Otkaži</button>
          </>
        )}
      </div>
    </article>
  );
}
