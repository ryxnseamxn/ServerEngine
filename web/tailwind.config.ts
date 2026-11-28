import type { Config } from "tailwindcss";

/**
 * Dopetrope (HTML5 UP, CCA 3.0) design tokens, lifted from the template's
 * assets/sass/main.scss so the app keeps the flat/minimal magazine look.
 */
const config: Config = {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        ink: {
          DEFAULT: "#252122",
          hover: "#353132",
          active: "#151112",
        },
        bodytext: "#5d5d5d",
        surface: "#ffffff",
        mainbg: "#f7f7f7",
        hairline: "#dddddd",
        hairline2: "#cccccc",
        fainttext: "#858484",
        accent: {
          DEFAULT: "#d52349",
          hover: "#e53359",
          active: "#c51349",
        },
        run: "#3f8f43",
        warn: "#b58900",
      },
      fontFamily: {
        sans: [
          '"Source Sans Pro"',
          "Helvetica",
          "Arial",
          "sans-serif",
        ],
      },
      maxWidth: {
        site: "70rem",
      },
    },
  },
  plugins: [],
};

export default config;