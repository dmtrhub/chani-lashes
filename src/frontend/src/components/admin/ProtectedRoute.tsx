import { useQuery } from "@tanstack/react-query";
import { useEffect, type ReactNode } from "react";
import { useNavigate } from "react-router-dom";
import { authApi } from "../../api/auth";
import type { AdminSession } from "../../api/types";

export function ProtectedRoute({ children }: { children: (session: AdminSession) => ReactNode }) {
  const navigate = useNavigate();
  const sessionQuery = useQuery({
    queryKey: ["admin-session"],
    queryFn: authApi.session,
    retry: false,
  });

  useEffect(() => {
    if (sessionQuery.isError) navigate("/admin/login", { replace: true });
  }, [navigate, sessionQuery.isError]);

  if (sessionQuery.isPending || sessionQuery.isError) {
    return <main className="admin-loading"><span className="loading-ring" /><p>Proveravamo pristup...</p></main>;
  }

  return <>{children(sessionQuery.data)}</>;
}
