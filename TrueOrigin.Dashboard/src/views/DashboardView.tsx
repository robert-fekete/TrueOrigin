import { useParams, useSearchParams } from "react-router-dom";
import { MetricsView } from "./metrics/MetricsView";
import { dashboardConfig } from "../config/dashboards";
import { useMemo } from "react";

export default function DashboardView() {
  const { dashboard } = useParams();
  const [searchParams] = useSearchParams();
  const variant = searchParams.get("variant") ?? undefined;

  const definition = dashboardConfig[dashboard ?? ""];
  const metrics = useMemo(() => {
    if (!definition) return [];
    return variant && definition.variantOverrides?.[variant]?.metrics
      ? definition.variantOverrides[variant].metrics
      : definition.metrics;
  }, [definition, variant]);

  if (!metrics || metrics.length === 0) {
    return (
      <div className="p-6 text-muted-foreground">
        No metrics defined for this dashboard.
      </div>
    );
  }

  return (
    <div className="p-4 grid grid-cols-1 md:grid-cols-2 gap-4">
      {metrics.map((props, i) => (
        <MetricsView key={i} {...props} />
      ))}
    </div>
  );
}
