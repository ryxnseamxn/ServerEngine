import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faDragon, faRightFromBracket } from "@fortawesome/free-solid-svg-icons";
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
    <section id="header" className="header-taper relative bg-texture-ink bg-ink pt-7">
      <div className="site-container">
        <div className="flex items-start justify-between gap-6">
          <h1 className="text-3xl">
            <a href="/" className="font-bold text-white no-underline">
              Provisioner
            </a>
          </h1>
          <div className="text-right">
            <div className="font-bold text-white">{profile.name}</div>
            <div className="text-sm text-white/50">{profile.email}</div>
          </div>
        </div>

        <section id="banner" className="pb-10 pt-10 text-center">
          <h2 className="text-4xl text-white">Game servers on demand.</h2>
          <p className="mt-2 text-xl text-white/60">
            Provision a real Pelican server in seconds, then control its lifecycle.
          </p>
          <div className="mt-5">
            <BannerModeChip system={system} />
          </div>
        </section>

        <nav id="nav" className="flex items-center justify-between border-t border-white/10 py-3">
          <ul className="flex list-none gap-6">
            <li>
              <NavLink href="/" isActive={activePage === "dashboard"}>Dashboard</NavLink>
            </li>
            {profile.isAdmin ? (
              <li>
                <NavLink href="/admin" isActive={activePage === "admin"}>Admin</NavLink>
              </li>
            ) : null}
            <li>
              <a href="/auth/logout" className="text-white/70 no-underline hover:text-white">
                <FontAwesomeIcon icon={faRightFromBracket} className="mr-1" />
                Log out
              </a>
            </li>
          </ul>
          {onNewRental ? (
            <button type="button" onClick={onNewRental} className="btn btn-red btn-sm">
              <FontAwesomeIcon icon={faDragon} />
              New Rental
            </button>
          ) : null}
        </nav>
      </div>
    </section>
  );
}

function NavLink({ href, isActive, children }: { href: string; isActive: boolean; children: string }) {
  const tone = isActive ? "font-bold text-accent" : "text-white/70 hover:text-white";
  return (
    <a href={href} className={`${tone} no-underline`}>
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
