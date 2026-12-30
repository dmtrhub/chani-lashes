import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { adminApi } from "../../api/adminApi";
import type { AdminService, AdminServicePayload } from "../../api/types";
import { AdminState } from "./AdminUtils";

export function ServicesTab() {
  const queryClient = useQueryClient();
  const [editing, setEditing] = useState<AdminService | null>(null);
  const [formOpen, setFormOpen] = useState(false);
  const services = useQuery({ queryKey: ["admin-services"], queryFn: adminApi.getServices });
  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: ["admin-services"] });
    void queryClient.invalidateQueries({ queryKey: ["services"] });
    void queryClient.invalidateQueries({ queryKey: ["availability"] });
  };
  const save = useMutation({
    mutationFn: ({ id, payload }: { id?: string; payload: AdminServicePayload }) =>
      id ? adminApi.updateService(id, payload) : adminApi.createService(payload),
    onSuccess: () => {
      invalidate();
      setFormOpen(false);
      setEditing(null);
    },
  });
  const toggle = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) => adminApi.setServiceActive(id, isActive),
    onSuccess: invalidate,
  });

  return (
    <section className="admin-panel">
      <div className="admin-section-heading">
        <div><p className="eyebrow">PONUDA STUDIJA</p><h2>Usluge</h2></div>
        <button type="button" className="button button-dark" onClick={() => { setEditing(null); setFormOpen(true); }}>Dodaj uslugu <span>+</span></button>
      </div>
      {formOpen && (
        <ServiceForm
          service={editing}
          isSaving={save.isPending}
          error={save.isError ? save.error.message : ""}
          onCancel={() => { setFormOpen(false); setEditing(null); save.reset(); }}
          onSubmit={(payload) => save.mutate({ id: editing?.id, payload })}
        />
      )}
      {services.isPending && <AdminState>Učitavamo usluge...</AdminState>}
      {services.isError && <AdminState error>{services.error.message}</AdminState>}
      {services.data?.length === 0 && <AdminState>Još uvek nema unetih usluga.</AdminState>}
      {services.data && services.data.length > 0 && (
        <div className="admin-card-list">
          {services.data.map((service) => (
            <article className="admin-service-card" key={service.id}>
              <div>
                <span className={`admin-status ${service.isActive ? "status-confirmed" : "status-cancelled"}`}>{service.isActive ? "Aktivna" : "Neaktivna"}</span>
                <h3>{service.name}</h3>
                <p>{service.description || "Bez opisa"}</p>
                <span className="admin-service-meta">{service.durationMinutes} min · {service.priceRsd.toLocaleString("sr-RS")} RSD · Redosled {service.displayOrder + 1}</span>
              </div>
              <div className="admin-service-actions">
                <button type="button" className="admin-action-button" onClick={() => { setEditing(service); setFormOpen(true); save.reset(); }}>Izmeni</button>
                <button type="button" className="admin-action-button" disabled={toggle.isPending} onClick={() => toggle.mutate({ id: service.id, isActive: !service.isActive })}>
                  {service.isActive ? "Deaktiviraj" : "Aktiviraj"}
                </button>
              </div>
            </article>
          ))}
        </div>
      )}
      {toggle.isError && <p className="admin-error" role="alert">{toggle.error.message}</p>}
    </section>
  );
}

function ServiceForm({ service, isSaving, error, onCancel, onSubmit }: {
  service: AdminService | null;
  isSaving: boolean;
  error: string;
  onCancel: () => void;
  onSubmit: (payload: AdminServicePayload) => void;
}) {
  const [name, setName] = useState(service?.name ?? "");
  const [description, setDescription] = useState(service?.description ?? "");
  const [durationMinutes, setDurationMinutes] = useState(service?.durationMinutes ?? 30);
  const [bufferMinutes, setBufferMinutes] = useState(service?.bufferMinutes ?? 15);
  const [priceRsd, setPriceRsd] = useState(service?.priceRsd ?? 0);
  const [displayOrder, setDisplayOrder] = useState(service?.displayOrder ?? 0);
  const [isActive, setIsActive] = useState(service?.isActive ?? true);

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    onSubmit({ name: name.trim(), description: description.trim(), durationMinutes, bufferMinutes, priceRsd, displayOrder, isActive });
  }

  return (
    <form className="admin-form-card service-form" onSubmit={submit}>
      <div className="admin-form-heading"><h3>{service ? "Izmena usluge" : "Nova usluga"}</h3><button type="button" onClick={onCancel} aria-label="Zatvori formu">×</button></div>
      <label>Naziv<input value={name} onChange={(event) => setName(event.target.value)} maxLength={120} required /></label>
      <label>Opis<textarea value={description} onChange={(event) => setDescription(event.target.value)} maxLength={1000} rows={3} /></label>
      <div className="admin-form-grid">
        <label>Trajanje (min)<input type="number" min={1} max={720} value={durationMinutes} onChange={(event) => setDurationMinutes(Number(event.target.value))} required /></label>
        <label>Pauza nakon tretmana (min)<input type="number" min={0} max={240} value={bufferMinutes} onChange={(event) => setBufferMinutes(Number(event.target.value))} required /></label>
        <label>Cena (RSD)<input type="number" min={0} step={1} value={priceRsd} onChange={(event) => setPriceRsd(Number(event.target.value))} required /></label>
        <label>Redosled<input type="number" min={0} value={displayOrder} onChange={(event) => setDisplayOrder(Number(event.target.value))} required /></label>
      </div>
      <label className="admin-checkbox"><input type="checkbox" checked={isActive} onChange={(event) => setIsActive(event.target.checked)} /> Aktivna usluga</label>
      {error && <p className="admin-error" role="alert">{error}</p>}
      <div className="admin-form-actions">
        <button type="button" className="admin-action-button" onClick={onCancel}>Odustani</button>
        <button type="submit" className="button button-dark" disabled={isSaving}>{isSaving ? "Čuvamo..." : "Sačuvaj uslugu"}</button>
      </div>
    </form>
  );
}
