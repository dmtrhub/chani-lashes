import { brand } from "../config/brand";
import { contact } from "../config/contact";

export function Footer() {
  return (
    <footer className="site-footer">
      <a className="brand footer-brand" href="#pocetak">
        <span className="brand-mark">{brand.mark}</span>
        <span><strong>{brand.name.toUpperCase()}</strong><small>{brand.tagline}</small></span>
      </a>
      <p>Pažljivo, nežno, samo za vas.</p>
      <div className="footer-details">
        <a href={contact.instagramUrl} target="_blank" rel="noreferrer">{contact.instagramHandle} ↗</a>
        <span>{contact.location}</span>
      </div>
      <small className="copyright">© {new Date().getFullYear()} {brand.name}. {brand.copyright}</small>
    </footer>
  );
}
