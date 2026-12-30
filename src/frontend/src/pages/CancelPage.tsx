import { useMutation, useQuery } from "@tanstack/react-query";
import { format } from "date-fns";
import { srLatn } from "date-fns/locale";
import { Link, useSearchParams } from "react-router-dom";
import { ApiError } from "../api/client";
import { publicApi } from "../api/publicApi";
import { brand } from "../config/brand";
import { contact } from "../config/contact";

export function CancelPage() {
  const [searchParams] = useSearchParams();
  const token = searchParams.get("token") ?? "";
  const query = useQuery({
    queryKey: ["cancel-preview", token],
    queryFn: () => publicApi.getCancellationPreview(token),
    enabled: Boolean(token),
    retry: false,
  });
  const cancelMutation = useMutation({ mutationFn: publicApi.cancelAppointment });
  const preview = query.data;
  const result = cancelMutation.data;
  const appointment = result ?? preview;
  const status = result?.status ?? preview?.status;
  const isCancelled = status === "Cancelled" || cancelMutation.isSuccess;

  return (
    <div className="cancel-page">
      <header className="site-header">
        <Link className="brand" to="/"><span className="brand-mark">{brand.mark}</span><span><strong>{brand.name.toUpperCase()}</strong><small>{brand.tagline}</small></span></Link>
        <Link className="back-link" to="/">← Nazad na početnu</Link>
      </header>
      <main className="cancel-main">
        <div className="cancel-card">
          {query.isPending && token ? <div className="cancel-loading"><span className="loading-ring" /><p>Učitavamo detalje termina...</p></div> : null}
          {!token ? <CancelNotice title="Nedostaje link za otkazivanje" message="Proverite da li ste otvorili ceo link iz email poruke." /> : null}
          {query.isError && token ? (
            <CancelNotice title="Link nije važeći" message={query.error instanceof ApiError && query.error.status === 404 ? "Link za otkazivanje nije pronađen ili je istekao." : query.error.message} />
          ) : null}
          {appointment && (
            <>
              <p className="eyebrow">{isCancelled ? "TERMIN JE OTKAZAN" : "DETALJI REZERVACIJE"}</p>
              <h1>{isCancelled ? "Vaš termin je otkazan." : "Pregled termina"}</h1>
              <div className="appointment-summary">
                <span>USLUGA<strong>{appointment.serviceName}</strong></span>
                <span>DATUM<strong>{formatApiDate(appointment.localDate)}</strong></span>
                <span>VREME<strong>{appointment.localStartTime} – {appointment.localEndTime}</strong></span>
                <span>STATUS<strong>{statusLabel(appointment.status)}</strong></span>
              </div>
              {cancelMutation.isError && <p className="form-error" role="alert">{cancelMutation.error.message}</p>}
              {status === "Confirmed" && preview?.canCancel && !cancelMutation.isSuccess && (
                <>
                  <p className="cancel-warning">Otkazivanje termina ne može da se poništi.</p>
                  <button className="button button-dark cancel-button" type="button" disabled={cancelMutation.isPending} onClick={() => cancelMutation.mutate({ token })}>
                    {cancelMutation.isPending ? "Otkazujemo..." : "Potvrdi otkazivanje"} <span>↗</span>
                  </button>
                </>
              )}
              {status === "Cancelled" && !cancelMutation.isSuccess && <p className="cancel-success">Ovaj termin je već otkazan.</p>}
              {status === "Completed" && <p className="cancel-success">Ovaj termin je već završen i ne može se otkazati.</p>}
              {cancelMutation.isSuccess && <p className="cancel-success">Žao nam je što nećete moći da dođete. Ako želite novi termin, slobodno nas kontaktirajte.</p>}
            </>
          )}
          <Link to="/" className="cancel-home">Povratak na početnu stranu ↗</Link>
        </div>
      </main>
      <footer className="site-footer cancel-footer">
        <a href={contact.instagramUrl} target="_blank" rel="noreferrer">{contact.instagramHandle} ↗</a>
        <small>© {new Date().getFullYear()} {brand.name}</small>
      </footer>
    </div>
  );
}

function CancelNotice({ title, message }: { title: string; message: string }) {
  return <div className="cancel-notice"><span>!</span><h1>{title}</h1><p>{message}</p></div>;
}

function formatApiDate(date: string) {
  return format(new Date(`${date}T12:00:00`), "d. MMMM yyyy.", { locale: srLatn });
}

function statusLabel(status: string) {
  if (status === "Confirmed") return "Potvrđen";
  if (status === "Cancelled") return "Otkazan";
  if (status === "Completed") return "Završen";
  return status;
}
