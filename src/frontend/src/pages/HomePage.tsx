import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { publicApi } from "../api/publicApi";
import { brand } from "../config/brand";
import { contact } from "../config/contact";
import { BookingSection } from "../components/BookingSection";
import { FaqSection } from "../components/FaqSection";
import { Footer } from "../components/Footer";
import { HeroSection } from "../components/HeroSection";
import { ServicesSection } from "../components/ServicesSection";

export function HomePage() {
  const [serviceId, setServiceId] = useState("");
  const servicesQuery = useQuery({ queryKey: ["services"], queryFn: publicApi.getServices });

  function chooseService(id: string) {
    setServiceId(id);
    document.getElementById("zakazivanje")?.scrollIntoView({ behavior: "smooth", block: "start" });
  }

  return (
    <div className="site-shell">
      <header className="site-header">
        <a className="brand" href="#pocetak" aria-label={`${brand.name} početna`}>
          <span className="brand-mark">{brand.mark}</span>
          <span><strong>{brand.name.toUpperCase()}</strong><small>{brand.tagline}</small></span>
        </a>
        <nav aria-label="Glavna navigacija">
          <a href="#usluge">Usluge</a>
          <a href="#zakazivanje">Zakazivanje</a>
          <a className="nav-instagram" href={contact.instagramUrl} target="_blank" rel="noreferrer">{contact.instagramHandle} ↗</a>
        </nav>
      </header>
      <main>
        <HeroSection />
        <section className="intro-strip">
          <p>Nežna rutina.<br /><em>Vaš prirodan sjaj.</em></p>
          <span className="strip-divider" />
          <p>Usporite na trenutak i prepustite se nezi osmišljenoj baš za vas.</p>
          <span className="strip-number">01 / 03</span>
        </section>
        <ServicesSection
          services={servicesQuery.data ?? []}
          isPending={servicesQuery.isPending}
          isError={servicesQuery.isError}
          selectedServiceId={serviceId}
          onChooseService={chooseService}
        />
        <BookingSection services={servicesQuery.data ?? []} serviceId={serviceId} onChooseService={setServiceId} />
        <FaqSection />
        <section className="closing-cta">
          <p className="eyebrow">VREME JE ZA VAŠ TRENUTAK</p>
          <h2>Malo nege. Mnogo <em>dobrog osećaja.</em></h2>
          <a className="button button-light" href="#zakazivanje">Zakaži termin <span>↗</span></a>
          <span className="closing-sparkle">✳</span>
        </section>
      </main>
      <Footer />
    </div>
  );
}
