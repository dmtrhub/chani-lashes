export const theme = {
  cream: "#FAF6F0",
  sand: "#F3ECE2",
  espresso: "#2C221E",
  bronze: "#B08968",
  gold: "#C5A059",
  muted: "#877a70",
  line: "rgba(44, 34, 30, .14)",
} as const;

export function applyTheme() {
  const root = document.documentElement;
  for (const [name, value] of Object.entries(theme)) {
    root.style.setProperty(`--${name}`, value);
  }
}
