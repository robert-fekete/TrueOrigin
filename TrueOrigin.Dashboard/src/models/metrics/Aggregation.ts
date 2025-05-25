
export const AllAggregations = [
  "min",
  "max",
  "sum",
  "count",
  "average",
] as const;

export type Aggregation = typeof AllAggregations[number];