import { useEffect, useState } from "react";
import { LineChart, Line, XAxis, YAxis, Tooltip, ResponsiveContainer } from "recharts";
import { Card, CardContent } from "../components/ui/card";

export interface MetricDefinition {
  namespace: string;
  topic: string;
  label: string;
}

export interface MetricsViewProps {
  from: Date;
  to: Date;
  resolution: "1m" | "1h" | "1d";
  aggregation: "min" | "max" | "avg";
  metrics: MetricDefinition[];
}

export interface MetricDataPoint {
  timestamp: string; // ISO string
  value: number;
}

export class MetricsFetcher {
  async fetch(params: {
    from: Date;
    to: Date;
    resolution: "1m" | "1h" | "1d";
    aggregation: "min" | "max" | "avg";
    metric: MetricDefinition;
  }): Promise<MetricDataPoint[]> {
    // Replace this with real REST call
    return new Array(60).fill(0).map((_, i) => ({
      timestamp: new Date(params.from.getTime() + i * 60000).toISOString(),
      value: Math.random() * 100,
    }));
  }
}

const fetcher = new MetricsFetcher();

export function MetricsView({ from, to, resolution, aggregation, metrics }: MetricsViewProps) {
  const [data, setData] = useState<Record<string, MetricDataPoint[]>>({});

  useEffect(() => {
    const load = async () => {
      const entries = await Promise.all(
        metrics.map(async (metric) => [
          metric.label,
          await fetcher.fetch({ from, to, resolution, aggregation, metric }),
        ])
      );
      setData(Object.fromEntries(entries));
    };
    load();
  }, [from, to, resolution, aggregation, metrics]);

  return (
    <Card>
      <CardContent className="p-4 h-[400px]">
        <ResponsiveContainer width="100%" height="100%">
          <LineChart>
            <XAxis dataKey="timestamp" />
            <YAxis />
            <Tooltip />
            {Object.entries(data).map(([label, points]) => (
              <Line
                key={label}
                dataKey="value"
                data={points}
                name={label}
                type="monotone"
                stroke="#8884d8"
                dot={false}
              />
            ))}
          </LineChart>
        </ResponsiveContainer>
      </CardContent>
    </Card>
  );
}

export default MetricsView;
