import { contact } from "../config/contact";

export function HeroSection() {
  return (
    <section id="pocetak" className="hero">
      <div className="hero-copy">
        <p className="eyebrow"><span /> MALI RITUAL, VELIKA RAZLIKA</p>
        <h1>Prirodan ten i savršeno podignute trepavice</h1>
        <p className="hero-lede">Mesto za trenutak nege, nežan sjaj i lepotu koja ostaje sasvim vaša.</p>
        <p className="hero-handle">Pratite nas <a href={contact.instagramUrl} target="_blank" rel="noreferrer">{contact.instagramHandle} ↗</a></p>
        <div className="hero-actions">
          <a className="button button-dark" href="#zakazivanje">Zakaži termin <span>↗</span></a>
          <a className="button button-outline" href="#usluge">Pogledaj usluge</a>
        </div>
        <div className="hero-note"><span className="note-star">✳</span><span>Pažljivo odabrani tretmani<br />i vreme samo za vas.</span></div>
      </div>
      <div className="hero-art" aria-label="Topla, prirodna lepota u Chani Lashes estetici" role="img">
        <div className="art-sun" />
        <div className="art-frame">
          <div className="art-silhouette"><span className="silhouette-face" /><span className="silhouette-hair" /><span className="silhouette-neck" /></div>
          <div className="art-caption">VAŠA LEPOTA, <em>nežno</em></div>
        </div>
        <div className="art-stamp">LEPO-<br />TA PO<br />MERI</div>
        <div className="art-small">CHANI · S LJUBAVLJU · BEOGRAD</div>
      </div>
      <a className="scroll-cue" href="#usluge"><span>↓</span> ISTRAŽITE</a>
    </section>
  );
}
