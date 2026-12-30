import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import type { FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { ApiError } from "../../api/client";
import { authApi } from "../../api/auth";
import { brand } from "../../config/brand";

export function AdminLoginPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [errorMessage, setErrorMessage] = useState("");
  const login = useMutation({
    mutationFn: () => authApi.login(username.trim(), password),
    onSuccess: (session) => {
      queryClient.setQueryData(["admin-session"], session);
      navigate("/admin", { replace: true });
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 401) {
        setErrorMessage("Email/korisničko ime ili lozinka nisu ispravni.");
      } else if (error instanceof ApiError && error.status === 429) {
        setErrorMessage("Previše pokušaja prijave. Sačekajte minut i pokušajte ponovo.");
      } else {
        setErrorMessage(error.message);
      }
    },
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorMessage("");
    login.mutate();
  }

  return (
    <main className="admin-login-page">
      <form className="admin-login-card" onSubmit={submit}>
        <Link className="brand" to="/" aria-label="Povratak na početnu stranu">
          <span className="brand-mark">{brand.mark}</span>
          <span><strong>{brand.name.toUpperCase()}</strong><small>ADMINISTRACIJA</small></span>
        </Link>
        <p className="eyebrow">ZAŠTIĆENI PRISTUP</p>
        <h1>Dobro došli nazad</h1>
        <label>Email ili korisničko ime<input autoComplete="username" value={username} onChange={(event) => setUsername(event.target.value)} required /></label>
        <label>Lozinka<input type="password" autoComplete="current-password" value={password} onChange={(event) => setPassword(event.target.value)} required /></label>
        {errorMessage && <p className="admin-error" role="alert">{errorMessage}</p>}
        <button className="button button-dark admin-submit" type="submit" disabled={login.isPending}>
          {login.isPending ? "Prijavljujemo..." : "Prijavi se"} <span>↗</span>
        </button>
        <Link className="admin-back-link" to="/">← Povratak na sajt</Link>
      </form>
    </main>
  );
}
