import { useParams, useSearchParams } from "react-router-dom";
import { MetricsView } from "../metrics/MetricsView";
import { dashboardConfig } from "../../config/dashboards";
import { useEffect, useMemo, useState } from "react";
import DateAndResolutionPicker from "../helpers/DateAndResolutionPicker";
import { Resolution } from "@/models/metrics/Resolution";
import MetricsClient from "@/models/metrics/MetricsClient";

const metricsClient = new MetricsClient();

export default function DashboardView() {
  const { dashboard } = useParams();
  const [searchParams] = useSearchParams();
  const variant = searchParams.get("variant") ?? undefined;

  const [from, setFrom] = useState<Date>(new Date());
  const [to, setTo] = useState<Date>(new Date());
  const [resolution, setResolution] = useState<Resolution>("1h");

  const definition = dashboardConfig[dashboard ?? ""];
  const [selectedPreset, setSelectedPreset] = useState<string | undefined>(
    definition.defaultDatePreset ?? "last_1_month"
  );

  // const metrics = useMemo(() => {
  //   if (!definition) return [];
  //   return variant && definition.variantOverrides?.[variant]?.metrics
  //     ? definition.variantOverrides[variant].metrics
  //     : definition.metrics;
  // }, [definition, variant]);

  useEffect(() => {
    return () => {
      metricsClient.clearCache();
    };
  }, []);

  const metrics = useMemo(() => {
    if (!definition) return [];
    return definition.metrics;
  }, [definition, variant]);

  if (!metrics || metrics.length === 0) {
    return <div className="p-6 text-muted-foreground">No metrics defined for this dashboard.</div>;
  }

  return (
    <>
      <div className="p-4 space-y-6 select-none">
        <DateAndResolutionPicker
          from={from}
          setFrom={setFrom}
          to={to}
          setTo={setTo}
          resolution={resolution}
          setResolution={setResolution}
          selectedPreset={selectedPreset}
          setSelectedPreset={setSelectedPreset}
        />
      </div>
      <div className="p-4 grid grid-cols-1 md:grid-cols-2 gap-4">
        {metrics.map((props, i) => (
          <MetricsView
            key={i}
            client={metricsClient}
            from={from}
            setFrom={setFrom}
            to={to}
            setTo={setTo}
            resetPreset={() => setSelectedPreset(undefined)}
            metricSelection={props.selection}
            resolution={resolution as Resolution}
            aggregation={props.aggregation}
            description={props.description}
          />
        ))}
      </div>
    </>
  );
}
