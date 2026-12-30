import type { FormEvent } from "react";
import type { AvailabilitySlot, Service } from "../api/types";

type BookingMode = "form" | "dm";
type FormValues = { clientFullName: string; clientPhone: string; clientEmail: string };

export function BookingForm({
  service,
  slot,
  mode,
  onModeChange,
  values,
  errors,
  error,
  isPending,
  onValueChange,
  onSubmit,
  onBookByDm,
}: {
  service: Service;
  slot: AvailabilitySlot;
  mode: BookingMode;
  onModeChange: (mode: BookingMode) => void;
  values: FormValues;
  errors: Record<string, string>;
  error: string;
  isPending: boolean;
  onValueChange: (field: keyof FormValues, value: string) => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  onBookByDm: () => void;
}) {
  return (
    <div className="booking-methods">
      <div className="selected-time"><span>ODABRANI TERMIN</span><strong>{slot.localStartTime} <i /> {service.name}</strong></div>
      <div className="method-tabs" role="tablist" aria-label="Način zakazivanja">
        <button type="button" role="tab" aria-selected={mode === "form"} className={mode === "form" ? "active" : ""} onClick={() => onModeChange("form")}>Rezerviši odmah</button>
        <button type="button" role="tab" aria-selected={mode === "dm"} className={mode === "dm" ? "active" : ""} onClick={() => onModeChange("dm")}>Zakaži u DM</button>
      </div>
      {mode === "form" ? (
        <form className="booking-form" onSubmit={onSubmit} noValidate>
          <p className="method-description">Unesite podatke i termin je odmah rezervisan.</p>
          <FormField id="clientFullName" label="Ime i prezime" placeholder="Vaše ime i prezime" value={values.clientFullName} error={errors.clientFullName} onChange={(value) => onValueChange("clientFullName", value)} />
          <FormField id="clientPhone" label="Broj telefona" placeholder="064 123 4567" type="tel" value={values.clientPhone} error={errors.clientPhone} onChange={(value) => onValueChange("clientPhone", value)} />
          <FormField id="clientEmail" label="Email" placeholder="ime@email.com" type="email" value={values.clientEmail} error={errors.clientEmail} onChange={(value) => onValueChange("clientEmail", value)} />
          {error && <p className="form-error" role="alert">{error}</p>}
          <button className="button button-dark submit-button" type="submit" disabled={isPending}>
            {isPending ? "Rezervišemo..." : "Potvrdi rezervaciju"} <span>↗</span>
          </button>
        </form>
      ) : (
        <div className="dm-panel">
          <p>Poslaćemo pripremljenu poruku sa izabranom uslugom i terminom.</p>
          <div className="dm-notice"><span>ⓘ</span><p>DM poruka ne zaključava termin. Termin je potvrđen tek kada vam vlasnica odgovori.</p></div>
          <button className="button button-bronze submit-button" type="button" onClick={onBookByDm}>Kopiraj poruku i otvori Instagram <span>↗</span></button>
        </div>
      )}
    </div>
  );
}

function FormField({ id, label, placeholder, type = "text", value, error, onChange }: {
  id: string;
  label: string;
  placeholder: string;
  type?: string;
  value: string;
  error?: string;
  onChange: (value: string) => void;
}) {
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
      <input id={id} type={type} placeholder={placeholder} value={value} aria-invalid={Boolean(error)} aria-describedby={error ? `${id}-error` : undefined} onChange={(event) => onChange(event.target.value)} />
      {error && <span className="field-error" id={`${id}-error`}>{error}</span>}
    </div>
  );
}
