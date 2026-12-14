/** LinkSpace look: deep violet header, light list surfaces, square corners everywhere. */
export const colors = {
  background: "#FBFAFD",
  surface: "#FFFFFF",
  header: "#24216B",
  onHeader: "#FFFFFF",
  onHeaderMuted: "#CECBF6",
  onHeaderSubtle: "#AFA9EC",
  primary: "#534AB7",
  onPrimary: "#FFFFFF",
  title: "#1F1D3D",
  text: "#1F1D3D",
  muted: "#6E6B8A",
  subtle: "#A3A1B8",
  emptyIcon: "#C9C6DD",
  border: "#E8E6F0",
  inputBorder: "#D4D1E3",
  segment: "#EEEDF5",
  badge: "#EEEDFE",
  onBadge: "#3C3489",
  error: "#A32D2D",
  errorBackground: "#FCEBEB",
  success: "#0F6E56",
  successBackground: "#E1F5EE",
  warning: "#FAEEDA",
  onWarning: "#633806",
};

/** Tinted avatar colors; one is picked per name so the same person always gets the same color. */
const AVATAR_TINTS = [
  { background: "#EEEDFE", text: "#3C3489" },
  { background: "#E1F5EE", text: "#085041" },
  { background: "#FAECE7", text: "#712B13" },
  { background: "#E6F1FB", text: "#0C447C" },
  { background: "#FBEAF0", text: "#72243E" },
  { background: "#FAEEDA", text: "#633806" },
];

export function avatarTint(seed: string): { background: string; text: string } {
  let hash = 0;
  for (const character of seed) {
    hash = (hash * 31 + character.charCodeAt(0)) >>> 0;
  }
  return AVATAR_TINTS[hash % AVATAR_TINTS.length];
}
