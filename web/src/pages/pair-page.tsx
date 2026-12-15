import { useEffect, useState } from "react";
import { apiGet, handleBackgroundError } from "../lib/api";
import { PairingDetails } from "../lib/framing";
import { PairForm } from "../components/pairing/pair-form";

type Load = { state: "loading" } | { state: "missing" } | { state: "found"; details: PairingDetails };

/** /pair?code=XXXX-XXXX: the owner approves the PC their host service is pairing. */
export function PairPage() {
  const code = new URLSearchParams(window.location.search).get("code") ?? "";
  const [load, setLoad] = useState<Load>({ state: "loading" });
  const [approved, setApproved] = useState(false);

  useEffect(() => {
    apiGet<PairingDetails>(`/api/node-pairing/${encodeURIComponent(code)}`).then(
      (details) => setLoad({ state: "found", details }),
      (err) => {
        handleBackgroundError(err);
        setLoad({ state: "missing" });
      },
    );
  }, [code]);

  return (
    <main className="flex min-h-screen items-center justify-center px-4 py-12">
      <section className="panel panel-feature w-full max-w-xl" aria-labelledby="pair-title">
        <header className="mb-5">
          <h1 id="pair-title" className="page-title">Add this PC</h1>
          <p className="page-lead tabular-nums">Code {code || "missing"}</p>
        </header>
        <PairBody load={load} approved={approved} onApproved={() => setApproved(true)} />
      </section>
    </main>
  );
}

function PairBody({ load, approved, onApproved }: { load: Load; approved: boolean; onApproved: () => void }) {
  if (load.state === "loading") return null;
  if (load.state === "missing")
    return <p>This code is wrong or has expired. Start pairing again on the PC to get a new one.</p>;
  if (approved || load.details.approved)
    return (
      <p>
        Approved. Your PC is finishing setup and will show up on your <a href="/">dashboard</a> in a minute or two.
      </p>
    );
  return <PairForm details={load.details} onApproved={onApproved} />;
}
