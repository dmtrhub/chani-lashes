import { faqGroups } from "../config/faq";

export function FaqSection() {
  return (
    <section className="faq-section section-pad">
      <div className="section-heading">
        <div><p className="eyebrow">DOBRO JE ZNATI</p><h2>Priprema &amp; nega</h2></div>
        <p>Odgovori na nekoliko malih pitanja<br />pre nego što izdvojite vreme za sebe.</p>
      </div>
      <div className="faq-grid">
        {faqGroups.map((group) => (
          <div className="faq-group" key={group.title}>
            <h3>{group.title}</h3>
            {group.questions.map(([question, answer]) => (
              <details key={question}>
                <summary>{question}<span>+</span></summary>
                <p>{answer}</p>
              </details>
            ))}
          </div>
        ))}
      </div>
    </section>
  );
}
