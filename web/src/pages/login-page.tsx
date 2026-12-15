export function LoginPage() {
  const params = new URLSearchParams(window.location.search);
  const authError = params.get("authError");
  // Keeps the query too: /pair?code=... has to survive the sign-in round trip.
  const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);

  return (
    <main className="flex min-h-screen items-center justify-center px-4 py-12">
      <section className="panel panel-feature w-full max-w-md" aria-labelledby="login-title">
        <h1 id="login-title" className="page-title">OwnBase</h1>
        <p className="page-lead">Game servers on your own PC.</p>

        {authError ? <p className="alert alert-err mt-5" role="alert">Sign-in failed: {authError}</p> : null}

        <p className="mt-5">
          Sign in to spin up game servers, watch them provision, and control their lifecycle.
        </p>

        <a href={`/auth/login?returnUrl=${returnUrl}`} className="btn btn-primary mt-6 w-full">
          Sign in
        </a>
      </section>
    </main>
  );
}
