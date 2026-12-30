import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { format } from "date-fns";
import { srLatn } from "date-fns/locale/sr-Latn";
import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import { ApiError } from "../api/client";
import { publicApi } from "../api/publicApi";
import type { Appointment, AvailabilitySlot, Service } from "../api/types";
import { contact } from "../config/contact";
import { BookingCalendar } from "./BookingCalendar";
import { BookingForm } from "./BookingForm";
import { Toast } from "./Toast";

type FormValues = { clientFullName: string; clientPhone: string; clientEmail: string };

export function BookingSection({ services, serviceId, onChooseService }: {
  services: Service[];
  serviceId: string;
  onChooseService: (id: string) => void;
}) {
  const queryClient = useQueryClient();
  const [selectedDate, setSelectedDate] = useState(new Date());
  const [selectedSlot, setSelectedSlot] = useState<AvailabilitySlot | null>(null);
  const [bookingMode, setBookingMode] = useState<"form" | "dm">("form");
  const [toast, setToast] = useState("");
  const [formValues, setFormValues] = useState<FormValues>({ clientFullName: "", clientPhone: "", clientEmail: "" });
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [bookingError, setBookingError] = useState("");
  const [confirmedAppointment, setConfirmedAppointment] = useState<Appointment | null>(null);
  const date = formatDate(selectedDate);
  const bookingKey = ["availability", serviceId, date] as const;
  const availabilityQuery = useQuery({
    queryKey: bookingKey,
    queryFn: () => publicApi.getAvailability(serviceId, date),
    enabled: Boolean(serviceId),
  });
  const createBooking = useMutation({
    mutationFn: publicApi.createAppointment,
    onSuccess: (appointment) => {
      setConfirmedAppointment(appointment);
      setBookingError("");
      setSelectedSlot(null);
      void queryClient.invalidateQueries({ queryKey: ["availability", serviceId, date] });
    },
    onError: (error) => {
      setBookingError(error.message);
      if (error instanceof ApiError && error.status === 409) {
        setSelectedSlot(null);
        void queryClient.invalidateQueries({ queryKey: ["availability", serviceId, date] });
      }
    },
  });

  useEffect(() => {
    setSelectedSlot(null);
    setConfirmedAppointment(null);
    setBookingError("");
  }, [serviceId]);

  const selectedService = services.find((service) => service.id === serviceId);
  const slots = availabilityQuery.data ?? [];
  const dateLabel = format(selectedDate, "EEEE, d. MMMM yyyy.", { locale: srLatn });

  function chooseService(id: string) {
    onChooseService(id);
    setSelectedSlot(null);
    setConfirmedAppointment(null);
    setBookingError("");
    document.getElementById("zakazivanje")?.scrollIntoView({ behavior: "smooth", block: "start" });
  }

  function chooseDate(date: Date | undefined) {
    if (!date) return;
    setSelectedDate(date);
    setSelectedSlot(null);
    setConfirmedAppointment(null);
  }

  function validateForm() {
    const nextErrors: Record<string, string> = {};
    if (formValues.clientFullName.trim().length < 2) nextErrors.clientFullName = "Unesite ime i prezime.";
    if (!/^(?:\+381|0)\d[\d\s-]{7,14}$/.test(formValues.clientPhone.trim())) {
      nextErrors.clientPhone = "Unesite ispravan broj telefona.";
    }
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(formValues.clientEmail.trim())) {
      nextErrors.clientEmail = "Unesite ispravnu email adresu.";
    }
    setFormErrors(nextErrors);
    return Object.keys(nextErrors).length === 0;
  }

  function submitBooking(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedService || !selectedSlot || !validateForm()) return;
    setBookingError("");
    createBooking.mutate({
      serviceId: selectedService.id,
      startAtUtc: selectedSlot.startAtUtc,
      clientFullName: formValues.clientFullName.trim(),
      clientPhone: formValues.clientPhone.trim(),
      clientEmail: formValues.clientEmail.trim(),
    });
  }

  async function bookByDm() {
    if (!selectedService || !selectedSlot) return;
    const message = `Zdravo! Želela bih da zakažem uslugu ${selectedService.name} za ${dateLabel} u ${selectedSlot.localStartTime}. Da li je termin slobodan?`;
    const instagramWindow = window.open(contact.instagramUrl, "_blank", "noopener,noreferrer");
    if (!instagramWindow) {
      setToast("Dozvolite otvaranje novog taba za Instagram.");
      return;
    }
    try {
      await navigator.clipboard.writeText(message);
      setToast("Poruka je kopirana!");
    } catch {
      setToast("Poruka nije mogla da se kopira. Pokušajte ponovo.");
    }
    window.setTimeout(() => setToast(""), 3500);
  }

  return (
    <section id="zakazivanje" className="booking-section section-pad">
      <div className="booking-top">
        <div><p className="eyebrow">VAŠ TERMIN, VAŠIM TEMPOM</p><h2>Rezervišite svoj trenutak</h2></div>
        <p>Odaberite uslugu i vreme koje vam odgovara.<br />Sve ostalo prepustite nama.</p>
      </div>
      {confirmedAppointment ? (
        <BookingConfirmation appointment={confirmedAppointment} />
      ) : (
        <div className="booking-card">
          <div className="booking-steps"><span><b>01</b> Usluga</span><i /><span><b>02</b> Datum i vreme</span><i /><span><b>03</b> Potvrda</span></div>
          <div className="booking-layout">
            <BookingCalendar
              services={services}
              serviceId={serviceId}
              selectedDate={selectedDate}
              onChooseService={chooseService}
              onChooseDate={chooseDate}
              selectedService={selectedService}
            />
            <div className="slots-panel">
              <div className="booking-subheading"><span className="step-dot">03</span><div><h3>Slobodni termini</h3><p className="date-display">{dateLabel}</p></div></div>
              {!serviceId ? (
                <div className="slot-placeholder"><span>◷</span><p>Prvo odaberite uslugu da biste videli dostupne termine.</p></div>
              ) : availabilityQuery.isPending ? (
                <div className="slots-grid" aria-label="Učitavanje slobodnih termina">{[1, 2, 3, 4, 5, 6].map((item) => <span className="slot-skeleton" key={item} />)}</div>
              ) : availabilityQuery.isError ? (
                <div className="state-message error-state" role="alert">Termini trenutno nisu dostupni. <button type="button" onClick={() => void availabilityQuery.refetch()}>Pokušajte ponovo</button></div>
              ) : slots.length === 0 ? (
                <div className="slot-placeholder"><span>☼</span><p>Za ovaj dan nema slobodnih termina.<br />Izaberite drugi datum.</p></div>
              ) : (
                <div className="slots-grid">
                  {slots.map((slot) => (
                    <button
                      type="button"
                      className={`slot-button${selectedSlot?.startAtUtc === slot.startAtUtc ? " active" : ""}`}
                      key={slot.startAtUtc}
                      onClick={() => { setSelectedSlot(slot); setBookingError(""); }}
                      aria-pressed={selectedSlot?.startAtUtc === slot.startAtUtc}
                    >{slot.localStartTime}</button>
                  ))}
                </div>
              )}
              {selectedSlot && selectedService && (
                <BookingForm
                  service={selectedService}
                  slot={selectedSlot}
                  mode={bookingMode}
                  onModeChange={setBookingMode}
                  values={formValues}
                  errors={formErrors}
                  error={bookingError}
                  isPending={createBooking.isPending}
                  onValueChange={(field, value) => setFormValues((current) => ({ ...current, [field]: value }))}
                  onSubmit={submitBooking}
                  onBookByDm={() => void bookByDm()}
                />
              )}
            </div>
          </div>
        </div>
      )}
      <Toast message={toast} />
    </section>
  );
}

function BookingConfirmation({ appointment }: { appointment: Appointment }) {
  return (
    <div className="confirmation-card" role="status">
      <span className="confirmation-icon">✓</span>
      <p className="eyebrow">REZERVACIJA JE POTVRĐENA</p>
      <h3>Radujemo se vašem dolasku.</h3>
      <p className="confirmation-detail">{appointment.serviceName} <i /> {formatApiDate(appointment.localDate)} <i /> {appointment.localStartTime}</p>
      <p>Potvrda rezervacije stiže na vaš email, uz .ics kalendarski poziv i siguran link za otkazivanje.</p>
      <a className="button button-dark" href={contact.instagramUrl} target="_blank" rel="noreferrer">Posetite Instagram <span>↗</span></a>
    </div>
  );
}

function formatDate(date: Date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}

function formatApiDate(date: string) {
  return format(new Date(`${date}T12:00:00`), "d. MMMM yyyy.", { locale: srLatn });
}
