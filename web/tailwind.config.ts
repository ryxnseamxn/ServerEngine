import type { Config } from "tailwindcss";

/** Layout utilities only; colours and faces come from src/tokens.css so every value has one home. */
const config: Config = {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        ink: { DEFAULT: "var(--color-ink)", 2: "var(--color-ink-2)" },
        muted: "var(--color-muted)",
        paper: { DEFAULT: "var(--color-paper)", 2: "var(--color-paper-2)", 3: "var(--color-paper-3)" },
        rule: "var(--color-rule)",
      },
      fontFamily: {
        sans: "var(--font-body)",
      },
      maxWidth: {
        site: "var(--container)",
      },
    },
  },
  plugins: [],
};

export default config;
