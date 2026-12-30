import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { authApi } from "../../api/auth";
import type { AdminSession } from "../../api/types";
import { AdminLayout } from "../../components/admin/AdminLayout";
import { AppointmentsTab } from "../../components/admin/AppointmentsTab";
import { AvailabilityBlocksTab } from "../../components/admin/AvailabilityBlocksTab";
import { AvailabilityScheduleTab } from "../../components/admin/AvailabilityScheduleTab";
import { ProtectedRoute } from "../../components/admin/ProtectedRoute";
import { ServicesTab } from "../../components/admin/ServicesTab";

type AdminTab = "appointments" | "services" | "schedule" | "blocks";

export function AdminDashboardPage() {
  return (
    <ProtectedRoute>
      {(session) => <AdminDashboard session={session} />}
    </ProtectedRoute>
  );
}

function AdminDashboard({ session }: { session: AdminSession }) {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [tab, setTab] = useState<AdminTab>("appointments");
  const logout = useMutation({
    mutationFn: authApi.logout,
    onSuccess: () => {
      queryClient.removeQueries({ queryKey: ["admin-session"] });
      navigate("/admin/login", { replace: true });
    },
    onError: (error) => window.alert(`Odjava nije uspela: ${error.message}`),
  });

  return (
    <AdminLayout username={session.username} isLoggingOut={logout.isPending} onLogout={() => logout.mutate()}>
      <div className="admin-heading">
        <p className="eyebrow">CHANI LASHES · PREGLED STUDIJA</p>
        <h1>Dobro došli</h1>
        <p>Upravljajte terminima, uslugama i dostupnošću studija.</p>
      </div>
      <nav className="admin-tabs" aria-label="Admin sekcije">
        <button className={tab === "appointments" ? "is-active" : ""} onClick={() => setTab("appointments")}>Termini</button>
        <button className={tab === "services" ? "is-active" : ""} onClick={() => setTab("services")}>Usluge</button>
        <button className={tab === "schedule" ? "is-active" : ""} onClick={() => setTab("schedule")}>Radno vreme / Raspored</button>
        <button className={tab === "blocks" ? "is-active" : ""} onClick={() => setTab("blocks")}>Blokade</button>
      </nav>
      {tab === "appointments" && <AppointmentsTab />}
      {tab === "services" && <ServicesTab />}
      {tab === "schedule" && <AvailabilityScheduleTab />}
      {tab === "blocks" && <AvailabilityBlocksTab />}
    </AdminLayout>
  );
}
