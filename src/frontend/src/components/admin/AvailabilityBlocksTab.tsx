import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { adminApi } from "../../api/adminApi";
import { AdminState, formatDateLabel, todayString } from "./AdminUtils";

export function AvailabilityBlocksTab() {
  const queryClient = useQueryClient();
  const [date, setDate] = useState(todayString());
  const [startTime, setStartTime] = useState("");
  const [endTime, setEndTime] = useState("");
  const [reason, setReason] = useState("");
  const blocks = useQuery({ queryKey: ["availability-blocks"], queryFn: adminApi.getAvailabilityBlocks });
  const invalidateBlocks = () => {
    void queryClient.invalidateQueries({ queryKey: ["availability-blocks"] });
    void queryClient.invalidateQueries({ queryKey: ["availability"] });
  };
  const create = useMutation({
    mutationFn: adminApi.createAvailabilityBlock,
    onSuccess: () => {
      invalidateBlocks();
      setStartTime("");
      setEndTime("");
      setReason("");
    },
  });
  const remove = useMutation({ mutationFn: adminApi.deleteAvailabilityBlock, onSuccess: invalidateBlocks });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    create.mutate({ date, startTime: startTime || null, endTime: endTime || null, reason: reason.trim() });
  }

  return (
    <section className="admin-panel">
      <div className="admin-section-heading"><div><p className="eyebrow">NERADNI PERIODI</p><h2>Blokade dostupnosti</h2></div></div>
      <form className="admin-form-card block-form" onSubmit={submit}>
        <h3>Dodaj blokadu</h3>
        <label>Datum<input type="date" value={date} onChange={(event) => setDate(event.target.value)} required /></label>
        <div className="admin-form-grid">
          <label>Od (opciono)<input type="time" value={startTime} onChange={(event) => setStartTime(event.target.value)} /></label>
          <label>Do (opciono)<input type="time" value={endTime} onChange={(event) => setEndTime(event.target.value)} /></label>
        </div>
        <p className="admin-form-hint">Ostavite oba vremena prazna da blokirate ceo dan.</p>
        <label>Razlog<input value={reason} onChange={(event) => setReason(event.target.value)} maxLength={300} placeholder="Odmor, pauza..." required /></label>
        {Boolean(startTime) !== Boolean(endTime) && <p className="admin-error" role="alert">Unesite oba vremena ili ostavite oba prazna.</p>}
        {create.isError && <p className="admin-error" role="alert">{create.error.message}</p>}
        <button type="submit" className="button button-dark" disabled={create.isPending || (Boolean(startTime) !== Boolean(endTime))}>
          {create.isPending ? "Dodajemo..." : "Dodaj blokadu"} <span>+</span>
        </button>
      </form>
      <div className="admin-section-heading block-list-heading"><div><p className="eyebrow">PREGLED</p><h3>Postojeće blokade</h3></div></div>
      {blocks.isPending && <AdminState>Učitavamo blokade...</AdminState>}
      {blocks.isError && <AdminState error>{blocks.error.message}</AdminState>}
      {blocks.data?.length === 0 && <AdminState>Nema unetih blokada.</AdminState>}
      {blocks.data && blocks.data.length > 0 && (
        <div className="admin-card-list">
          {blocks.data.map((block) => {
            const allDay = block.localStartTime.startsWith("00:00") && block.localEndTime.startsWith("00:00");
            return (
              <article className="admin-block-card" key={block.id}>
                <div><h3>{formatDateLabel(block.localDate)}</h3><p>{allDay ? "Ceo dan" : `${block.localStartTime.slice(0, 5)}–${block.localEndTime.slice(0, 5)}`}</p><span>{block.reason || "Bez navedenog razloga"}</span></div>
                <button type="button" className="admin-action-button danger" disabled={remove.isPending} onClick={() => {
                  if (window.confirm("Da li sigurno želite da obrišete ovu blokadu?")) remove.mutate(block.id);
                }}>Obriši</button>
              </article>
            );
          })}
        </div>
      )}
      {remove.isError && <p className="admin-error" role="alert">{remove.error.message}</p>}
    </section>
  );
}
