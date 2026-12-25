export const themes = [
  { id: "Light", accent: "#C2410C" },
  { id: "Dark", accent: "#FF6A00" },
  { id: "ContrastLight", accent: "#8A2E00" },
  { id: "ContrastDark", accent: "#FF8A3D" }
];

const vars = {
  Light: {
    accent: "#C2410C", "accent-dark": "#9A3409", page: "#FFFFFF", surface: "#F4F4F6",
    field: "#FFFFFF", text: "#111111", muted: "#4B4B52", hairline: "#D6D6DC",
    in: "#ECECF0", out: "#C2410C", sent: "#FFFFFF", check: "#1F6FEB",
    btn: "#FFFFFF", online: "#1E7D32", offline: "#6E6E78", danger: "#C62828"
  },
  Dark: {
    accent: "#FF6A00", "accent-dark": "#E55E00", page: "#121212", surface: "#1E1E20",
    field: "#2A2A2C", text: "#FFFFFF", muted: "#A8A8B0", hairline: "#34343A",
    in: "#2A2A2C", out: "#FF6A00", sent: "#111111", check: "#5AC8FA",
    btn: "#111111", online: "#34C759", offline: "#9A9AA2", danger: "#FF5A4E"
  },
  ContrastLight: {
    accent: "#8A2E00", "accent-dark": "#6B2300", page: "#FFFFFF", surface: "#FFFFFF",
    field: "#FFFFFF", text: "#000000", muted: "#2B2B2B", hairline: "#000000",
    in: "#E8E8E8", out: "#8A2E00", sent: "#FFFFFF", check: "#0000CC",
    btn: "#FFFFFF", online: "#006400", offline: "#333333", danger: "#B00000"
  },
  ContrastDark: {
    accent: "#FF8A3D", "accent-dark": "#E06A1F", page: "#000000", surface: "#000000",
    field: "#0A0A0A", text: "#FFFFFF", muted: "#E0E0E0", hairline: "#FFFFFF",
    in: "#1A1A1A", out: "#FF8A3D", sent: "#000000", check: "#66D9FF",
    btn: "#000000", online: "#4ADE80", offline: "#C8C8D0", danger: "#FF6B6B"
  }
};

// Ids saved by the old seven-theme catalog map onto the four current themes.
const legacyIds = {
  DarkFlame: "Dark",
  Night: "Dark",
  ColdBlue: "Dark",
  Forest: "Dark",
  LightFlame: "Light",
  Mono: "ContrastDark",
  BlackWhite: "ContrastDark"
};

export function normalizeThemeId(id) {
  return vars[id] ? id : (legacyIds[id] ?? "Dark");
}

export function applyTheme(id) {
  const v = vars[normalizeThemeId(id)];
  const root = document.documentElement;
  for (const [k, val] of Object.entries(v)) root.style.setProperty(`--${k}`, val);
}
