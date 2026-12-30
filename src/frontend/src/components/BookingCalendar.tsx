import { format, isBefore, startOfDay } from "date-fns";
import { srLatn } from "date-fns/locale/sr-Latn";
import { DayPicker } from "react-day-picker";
import type { Service } from "../api/types";

const today = startOfDay(new Date());

export function BookingCalendar({
  services,
  serviceId,
  selectedDate,
  onChooseService,
  onChooseDate,
  selectedService,
}: {
  services: Service[];
  serviceId: string;
  selectedDate: Date;
  onChooseService: (id: string) => void;
  onChooseDate: (date: Date | undefined) => void;
  selectedService?: Service;
}) {
  return (
    <div className="calendar-panel">
      <div className="booking-subheading"><span className="step-dot">01</span><div><h3>Izaberite uslugu</h3><p>Koji tretman želite?</p></div></div>
      <label className="field-label" htmlFor="service-select">USLUGA</label>
      <select id="service-select" className="service-select" value={serviceId} onChange={(event) => onChooseService(event.target.value)}>
        <option value="">Odaberite uslugu</option>
        {services.map((service) => <option value={service.id} key={service.id}>{service.name}</option>)}
      </select>
      <div className="booking-subheading calendar-title"><span className="step-dot">02</span><div><h3>Odaberite datum</h3><p>Izaberite dan koji vam odgovara.</p></div></div>
      <DayPicker
        mode="single"
        locale={srLatn}
        selected={selectedDate}
        onSelect={onChooseDate}
        disabled={(date) => isBefore(startOfDay(date), today)}
        weekStartsOn={1}
        showOutsideDays
        labels={{
          labelNav: () => "Navigacija kalendara",
          labelPrevious: () => "Prethodni mesec",
          labelNext: () => "Sledeći mesec",
          labelGrid: (date) => format(date, "LLLL yyyy.", { locale: srLatn }),
          labelDayButton: (date, modifiers) => [
            format(date, "EEEE, d. LLLL yyyy.", { locale: srLatn }),
            modifiers.today ? "danas" : "",
            modifiers.selected ? "izabrani datum" : "",
          ].filter(Boolean).join(", "),
        }}
        className="booking-calendar"
        classNames={{ today: "calendar-today", selected: "calendar-selected", disabled: "calendar-disabled" }}
      />
      {selectedService && <div className="selected-service-note"><span>✦</span> {selectedService.name} · {selectedService.durationMinutes} min · {selectedService.priceRsd.toLocaleString("sr-RS")} RSD</div>}
    </div>
  );
}
