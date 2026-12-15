import { Profile, SystemStatus } from "../../lib/framing";
import { StatusChip } from "../common/status-chip";

export function Header({
  profile,
  system,
  activePage,
  onNewRental,
}: {
  profile: Profile;
  system: SystemStatus | null;
  activePage: "dashboard" | "admin";
  onNewRental?: () => void;
}) {
  return (
    <>
      <header id="header" className="topbar">
        <div className="container topbar-inner">
          <a href="/" className="wordmark" aria-label="OwnBase home">
            OwnBase
          </a>
          <nav id="nav" aria-label="Main">
            <ul className="flex list-none gap-1 p-0">
              <li>
                <NavLink href="/" isActive={activePage === "dashboard"}>Dashboard</NavLink>
              </li>
              {profile.isAdmin ? (
                <li>
                  <NavLink href="/admin" isActive={activePage === "admin"}>Admin</NavLink>
                </li>
              ) : null}
            </ul>
          </nav>
          <div className="account">
            <div className="account-id min-w-0 text-right">
              <div className="account-name truncate">{profile.name}</div>
              <div className="account-email truncate">{profile.email}</div>
            </div>
            <a href="/auth/logout" className="btn btn-on-dark btn-sm">
              Log out
            </a>
          </div>
        </div>
      </header>

      <section id="banner" className="container pt-10">
        <div className="page-head !mb-0">
          <div>
            <h1 className="page-title">Game servers on demand.</h1>
            <p className="page-lead">Provision a real Pelican server in seconds, then control its lifecycle.</p>
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <BannerModeChip system={system} />
            {onNewRental ? (
              <button type="button" onClick={onNewRental} className="btn btn-primary">
                New rental
              </button>
            ) : null}
          </div>
        </div>
      </section>
    </>
  );
}

function NavLink({ href, isActive, children }: { href: string; isActive: boolean; children: string }) {
  return (
    <a href={href} className="nav-link" aria-current={isActive ? "page" : undefined}>
      {children}
    </a>
  );
}

function BannerModeChip({ system }: { system: SystemStatus | null }) {
  if (!system) return <StatusChip tone="muted" label="Loading system" />;
  return system.mode === "real"
    ? <StatusChip tone="ok" label="Real mode" />
    : <StatusChip tone="warn" label="Demo mode (dry-run)" />;
}
