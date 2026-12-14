import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faRocket } from "@fortawesome/free-solid-svg-icons";

export function LoginPage() {
  const params = new URLSearchParams(window.location.search);
  const authError = params.get("authError");
  // Keeps the query too: /pair?code=... has to survive the sign-in round trip.
  const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);

  return (
    <div className="flex min-h-screen items-center justify-center px-6">
      <section className="box w-full max-w-md text-center">
        <header>
          <h2 className="text-3xl">OwnBase</h2>
          <p>Game servers on your own PC.</p>
        </header>

        {authError ? (
          <div className="chip chip-err mx-auto mb-5 max-w-fit">
            <span className="chip-dot" />
            Sign-in failed: {authError}
          </div>
        ) : null}

        <p className="text-bodytext">
          Sign in to spin up game servers, watch them provision, and control
          their lifecycle.
        </p>

        <footer className="mt-6 flex justify-center gap-4">
          <a href={`/auth/login?returnUrl=${returnUrl}`} className="btn btn-red btn-large">
            <FontAwesomeIcon icon={faRocket} />
            Sign in
          </a>
        </footer>
      </section>
    </div>
  );
}
