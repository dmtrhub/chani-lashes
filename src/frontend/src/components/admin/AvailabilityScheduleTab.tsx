import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { adminApi } from "../../api/adminApi";
import type { AdminAvailabilityWindow, AdminAvailabilityWindowPayload } from "../../api/types";
import { AdminState, dateOffsetString, formatDateLabel, localDateString, todayString } from "./AdminUtils";

const WEEKDAYS = [
  { value: 1, label: "Pon" },
  { value: 2, label: "Uto" },
  { value: 3, label: "Sre" },
  { value: 4, label: "Čet" },
  { value: 5, label: "Pet" },
  { value: 6, label: "Sub" },
  { value: 0, label: "Ned" },
];

type EntryMode = "single" | "period";
type ListPeriod = "week" | "month";

function getListRange(period: ListPeriod) {
  const today = new Date();
  if (period === "month") {
    return {
      from: localDateString(new Date(today.getFullYear(), today.getMonth(), 1)),
      to: localDateString(new Date(today.getFullYear(), today.getMonth() + 1, 0)),
    };
  }

  const monday = new Date(today);
  monday.setDate(today.getDate() - ((today.getDay() + 6) % 7));
  const sunday = new Date(monday);
  sunday.setDate(monday.getDate() + 6);
  return { from: localDateString(monday), to: localDateString(sunday) };
}

export function AvailabilityScheduleTab() {
  const queryClient = useQueryClient();
  const [entryMode, setEntryMode] = useState<EntryMode>("single");
  const [listPeriod, setListPeriod] = useState<ListPeriod>("week");
  const [date, setDate] = useState(todayString());
  const [fromDate, setFromDate] = useState(todayString());
  const [toDate, setToDate] = useState(dateOffsetString(30));
  const [startTime, setStartTime] = useState("10:00");
  const [endTime, setEndTime] = useState("15:00");
  const [note, setNote] = useState("");
  const [daysOfWeek, setDaysOfWeek] = useState<number[]>([1, 3, 5]);
  const range = getListRange(listPeriod);
  const windows = useQuery({
    queryKey: ["availability-windows", range.from, range.to],
    queryFn: () => adminApi.getAvailabilityWindows(range.from, range.to),
  });
  const invalidateWindows = () => {
    void queryClient.invalidateQueries({ queryKey: ["availability-windows"] });
    void queryClient.invalidateQueries({ queryKey: ["availability"] });
  };
  const create = useMutation({
    mutationFn: adminApi.createAvailabilityWindows,
    onSuccess: () => {
      invalidateWindows();
      setStartTime("10:00");
      setEndTime("15:00");
      setNote("");
    },
  });
  const remove = useMutation({ mutationFn: adminApi.deleteAvailabilityWindow, onSuccess: invalidateWindows });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const common = { startTime, endTime, note: note.trim() || null };
    const payload: AdminAvailabilityWindowPayload = entryMode === "single"
      ? { ...common, dates: [date] }
      : { ...common, fromDate, toDate, daysOfWeek };
    create.mutate(payload);
  }

  function toggleDay(day: number) {
    setDaysOfWeek((selected) => selected.includes(day)
      ? selected.filter((item) => item !== day)
      : [...selected, day]);
  }

  const groupedWindows = windows.data?.reduce<Record<string, AdminAvailabilityWindow[]>>((groups, availabilityWindow) => {
    (groups[availabilityWindow.date] ??= []).push(availabilityWindow);
    return groups;
  }, {});

  return (
    <section className="admin-panel">
      <div className="admin-section-heading">
        <div><p className="eyebrow">RADNO VREME STUDIJA</p><h2>Raspored dostupnosti</h2></div>
      </div>
      <div className="admin-schedule-modes" role="group" aria-label="Način unosa rasporeda">
        <button type="button" className={entryMode === "single" ? "is-active" : ""} onClick={() => setEntryMode("single")}>Jedan dan</button>
        <button type="button" className={entryMode === "period" ? "is-active" : ""} onClick={() => setEntryMode("period")}>Period i dani u nedelji</button>
      </div>
      <form className="admin-form-card schedule-form" onSubmit={submit}>
        <h3>{entryMode === "single" ? "Dodaj radno vreme za jedan dan" : "Dodaj radno vreme za period"}</h3>
        {entryMode === "single" ? (
          <label>Datum<input type="date" value={date} onChange={(event) => setDate(event.target.value)} required /></label>
        ) : (
          <>
            <div className="admin-form-grid">
              <label>Od datuma<input type="date" value={fromDate} onChange={(event) => setFromDate(event.target.value)} required /></label>
              <label>Do datuma<input type="date" value={toDate} onChange={(event) => setToDate(event.target.value)} required /></label>
            </div>
            <fieldset className="availability-days">
              <legend>Dani u nedelji</legend>
              {WEEKDAYS.map((day) => (
                <label className="admin-checkbox" key={day.value}>
                  <input type="checkbox" checked={daysOfWeek.includes(day.value)} onChange={() => toggleDay(day.value)} />
                  {day.label}
                </label>
              ))}
            </fieldset>
          </>
        )}
        <div className="admin-form-grid">
          <label>Od<input type="time" value={startTime} onChange={(event) => setStartTime(event.target.value)} required /></label>
          <label>Do<input type="time" value={endTime} onChange={(event) => setEndTime(event.target.value)} required /></label>
        </div>
        <label>Napomena (opciono)<input value={note} onChange={(event) => setNote(event.target.value)} maxLength={300} placeholder="Na primer: popodnevna smena" /></label>
        {startTime && endTime && endTime <= startTime && <p className="admin-error" role="alert">Vreme završetka mora biti nakon vremena početka.</p>}
        {entryMode === "period" && fromDate && toDate && toDate < fromDate && <p className="admin-error" role="alert">Krajnji datum mora biti isti ili nakon početnog.</p>}
        {entryMode === "period" && daysOfWeek.length === 0 && <p className="admin-error" role="alert">Izaberite najmanje jedan dan u nedelji.</p>}
        {create.isError && <p className="admin-error" role="alert">{create.error.message}</p>}
        <button
          type="submit"
          className="button button-dark"
          disabled={create.isPending || endTime <= startTime ||
            (entryMode === "period" && (toDate < fromDate || daysOfWeek.length === 0))}
        >
          {create.isPending ? "Dodajemo..." : "Dodaj radno vreme"} <span>+</span>
        </button>
      </form>

      <div className="admin-section-heading schedule-list-heading">
        <div><p className="eyebrow">PREGLED</p><h3>Uneti radni termini</h3></div>
        <div className="admin-schedule-period" role="group" aria-label="Period pregleda">
          <button type="button" className={listPeriod === "week" ? "is-active" : ""} onClick={() => setListPeriod("week")}>Ova nedelja</button>
          <button type="button" className={listPeriod === "month" ? "is-active" : ""} onClick={() => setListPeriod("month")}>Ovaj mesec</button>
        </div>
      </div>
      {windows.isPending && <AdminState>Učitavamo raspored...</AdminState>}
      {windows.isError && <AdminState error>{windows.error.message}</AdminState>}
      {windows.data?.length === 0 && <AdminState>Nema unetog radnog vremena za izabrani period.</AdminState>}
      {groupedWindows && Object.entries(groupedWindows).map(([windowDate, dayWindows]) => (
        <div className="availability-date-group" key={windowDate}>
          <h4>{formatDateLabel(windowDate)}</h4>
          <div className="admin-card-list">
            {dayWindows.map((availabilityWindow) => (
              <article className="admin-block-card" key={availabilityWindow.id}>
                <div>
                  <p>{availabilityWindow.startTime.slice(0, 5)}–{availabilityWindow.endTime.slice(0, 5)}</p>
                  {availabilityWindow.note && <span>{availabilityWindow.note}</span>}
                </div>
                <button
                  type="button"
                  className="admin-action-button danger"
                  disabled={remove.isPending}
                  onClick={() => {
                    if (globalThis.window.confirm("Da li sigurno želite da obrišete ovaj radni termin?")) {
                      remove.mutate(availabilityWindow.id);
                    }
                  }}
                >
                  Obriši
                </button>
              </article>
            ))}
          </div>
        </div>
      ))}
      {remove.isError && <p className="admin-error" role="alert">{remove.error.message}</p>}
    </section>
  );
}
