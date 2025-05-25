
export const AllResolutions = [
  "1m",
  "5m",
  "1h",
  "12h",
  "1d",
] as const;

export type Resolution = typeof AllResolutions[number];