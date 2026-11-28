import { useEffect, useState } from "react";
import { apiGet, UnauthenticatedError } from "../lib/api";
import { Profile } from "../lib/framing";

export type Session =
  | { status: "loading" }
  | { status: "anonymous" }
  | { status: "authenticated"; profile: Profile };

export function useSession(): Session {
  const [session, setSession] = useState<Session>({ status: "loading" });

  useEffect(() => {
    apiGet<Profile>("/api/me").then(
      (profile) => setSession({ status: "authenticated", profile }),
      (err) => {
        if (!(err instanceof UnauthenticatedError)) console.error(err);
        setSession({ status: "anonymous" });
      },
    );
  }, []);

  return session;
}
