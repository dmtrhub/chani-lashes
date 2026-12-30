import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { brand } from "../../config/brand";

export function AdminLayout({ username, isLoggingOut, onLogout, children }: {
  username: string;
  isLoggingOut: boolean;
  onLogout: () => void;
  children: ReactNode;
}) {
  return (
    <div className="admin-shell">
      <header className="admin-header">
        <Link className="brand" to="/">
          <span className="brand-mark">{brand.mark}</span>
          <span><strong>{brand.name.toUpperCase()}</strong><small>ADMINISTRACIJA</small></span>
        </Link>
        <div className="admin-account">
          <span>{username}</span>
          <button type="button" className="admin-logout" onClick={onLogout} disabled={isLoggingOut}>{isLoggingOut ? "Odjava..." : "Odjavi se"}</button>
        </div>
      </header>
      <main className="admin-main">{children}</main>
    </div>
  );
}
