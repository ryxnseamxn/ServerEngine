import { AdminPage } from "./pages/admin-page";
import { DashboardPage } from "./pages/dashboard-page";
import { LoginPage } from "./pages/login-page";
import { PairPage } from "./pages/pair-page";
import { useSession } from "./hooks/use-session";

export function App() {
  const session = useSession();

  if (session.status === "loading") return null;
  if (session.status === "anonymous") return <LoginPage />;
  if (window.location.pathname === "/pair") return <PairPage />;
  // Non-admins who land on /admin just get the dashboard; the API enforces the role either way.
  if (window.location.pathname === "/admin" && session.profile.isAdmin) {
    return <AdminPage profile={session.profile} />;
  }
  return <DashboardPage profile={session.profile} />;
}
