import { format } from "date-fns";
import { srLatn } from "date-fns/locale";

export function AdminState({ children, error = false }: { children: string; error?: boolean }) {
  return <div className={`admin-state${error ? " is-error" : ""}`} role={error ? "alert" : undefined}>{children}</div>;
}

export function localDateString(date: Date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}

export function todayString() {
  return localDateString(new Date());
}

export function dateOffsetString(days: number) {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return localDateString(date);
}

export function formatDateLabel(value: string) {
  return format(new Date(`${value}T12:00:00`), "EEEE, d. MMMM yyyy.", { locale: srLatn });
}

export function appointmentStatusLabel(status: string) {
  if (status === "Confirmed") return "Potvrđen";
  if (status === "Completed") return "Završen";
  if (status === "Cancelled") return "Otkazan";
  return status;
}
