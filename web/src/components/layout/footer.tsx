import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faGithub, faLinkedin, faXTwitter } from "@fortawesome/free-brands-svg-icons";

const BUILT_ON = [
  { href: "https://pelican.dev", label: "Pelican panel & wings" },
  { href: "https://zitadel.com", label: "Zitadel (OIDC)" },
  { href: "https://www.postgresql.org", label: "PostgreSQL" },
  { href: "https://dotnet.microsoft.com", label: "ASP.NET Core" },
  { href: "https://react.dev", label: "React" },
];

const SOCIAL = [
  { href: "https://github.com", label: "GitHub", icon: faGithub },
  { href: "https://www.linkedin.com", label: "LinkedIn", icon: faLinkedin },
  { href: "https://x.com", label: "X / Twitter", icon: faXTwitter },
];

export function Footer() {
  return (
    <footer id="footer" className="bg-texture-ink bg-ink text-fainttext">
      <div className="site-container grid gap-10 py-14 md:grid-cols-3">
        <section>
          <header className="mb-4">
            <h2 className="text-white">What is this?</h2>
          </header>
          <p className="mb-4 text-sm">
            Provisioner is a game-server provisioning engine: an ASP.NET Core
            app queues rental jobs in Postgres and drives the Pelican panel with
            real allocations, servers and lifecycle control.
          </p>
          <a href="/auth/logout" className="btn btn-red btn-sm">
            I&apos;m done for now
          </a>
        </section>

        <section>
          <header className="mb-4">
            <h2 className="text-white">Built on</h2>
          </header>
          <ul className="divided">
            {BUILT_ON.map((item) => (
              <li key={item.href}>
                <a href={item.href} target="_blank" rel="noreferrer" className="!text-fainttext hover:!text-white">
                  {item.label}
                </a>
              </li>
            ))}
          </ul>
        </section>

        <section>
          <header className="mb-4">
            <h2 className="text-white">On the shelf</h2>
          </header>
          <ul className="social">
            {SOCIAL.map((item) => (
              <li key={item.href}>
                <a href={item.href} target="_blank" rel="noreferrer" aria-label={item.label}>
                  <FontAwesomeIcon icon={item.icon} />
                </a>
              </li>
            ))}
          </ul>
        </section>
      </div>

      <div id="copyright" className="border-t border-white/10 py-6 text-center text-sm">
        <div className="site-container">
          &copy; 2026 Provisioner. All rights reserved. &nbsp;|&nbsp; Design:{" "}
          <a href="https://html5up.net">HTML5 UP</a>
          &nbsp;·&nbsp; icons: <a href="https://fontawesome.com">Font Awesome</a>
        </div>
      </div>
    </footer>
  );
}
