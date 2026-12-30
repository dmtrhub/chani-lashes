import type { Service } from "../api/types";

export function ServicesSection({
  services,
  isPending,
  isError,
  selectedServiceId,
  onChooseService,
}: {
  services: Service[];
  isPending: boolean;
  isError: boolean;
  selectedServiceId: string;
  onChooseService: (id: string) => void;
}) {
  return (
    <section id="usluge" className="services-section section-pad">
      <div className="section-heading">
        <div><p className="eyebrow">MALI TRENUTAK ZA VAS</p><h2>Usluge &amp; cenovnik</h2></div>
        <p>Jednostavni tretmani, pažljivo izvedeni.<br />Izaberite ono zbog čega ćete se osećati lepo.</p>
      </div>
      {isPending ? (
        <div className="service-grid" aria-label="Učitavanje usluga">
          {[1, 2, 3].map((item) => <div className="service-skeleton" key={item} />)}
        </div>
      ) : isError ? (
        <div className="state-message error-state" role="alert">Usluge trenutno nisu dostupne. Proverite vezu i pokušajte ponovo.</div>
      ) : services.length === 0 ? (
        <div className="state-message">Trenutno nema dostupnih usluga.</div>
      ) : (
        <div className="service-grid">
          {services.map((service, index) => (
            <button
              type="button"
              className={`service-card service-card-${index % 3}${service.id === selectedServiceId ? " is-selected" : ""}`}
              key={service.id}
              onClick={() => onChooseService(service.id)}
            >
              <span className="service-index">0{index + 1} <span>↗</span></span>
              <span className="service-ornament" aria-hidden="true">{index % 3 === 0 ? "◒" : index % 3 === 1 ? "✳" : "〰"}</span>
              <span className="service-info">
                <strong>{service.name}</strong>
                <span>{service.description}</span>
                <span className="service-meta">{service.durationMinutes} min <i /> {service.priceRsd.toLocaleString("sr-RS")} RSD</span>
              </span>
              <span className="service-action">Izaberite uslugu <b>↗</b></span>
            </button>
          ))}
        </div>
      )}
    </section>
  );
}
