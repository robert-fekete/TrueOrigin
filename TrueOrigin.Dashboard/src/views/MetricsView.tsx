import { useEffect, useState } from "react";
import {
  LineChart,
  Line,
  XAxis,
  YAxis,
  Tooltip,
  ResponsiveContainer,
  CartesianGrid,
} from "recharts";
import {
  Card,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import {
  ChartConfig,
  ChartContainer,
  ChartTooltip,
  ChartTooltipContent,
} from "@/components/ui/chart";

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
  perf: number;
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
      perf: Math.random() * 100,
      average: Math.random() * 100,
    }));
  }
}

const fetcher = new MetricsFetcher();

export function MetricsView({
  from,
  to,
  resolution,
  aggregation,
  metrics,
}: MetricsViewProps) {
  const [data, setData] = useState<MetricDataPoint[]>([]);

  console.log(metrics);
  const metric = metrics[0];
  useEffect(() => {
    const load = async () => {
      const entries = await fetcher.fetch({
        from,
        to,
        resolution,
        aggregation,
        metric,
      });
      setData(entries);
      console.log(entries);
    };
    load();
  }, [from, to, resolution, aggregation, metrics]);

  const chartConfig = {
    perf: {
      label: "Desktop",
      color: "var(--chart-1)",
    },
    average: {
      label: "Mobile",
      color: "var(--chart-5)",
    },
  } satisfies ChartConfig;

  return (
    <Card>
      <CardContent className="p-4 h-[400px]">
        <ResponsiveContainer width="100%" height="100%">
          <ChartContainer config={chartConfig}>
            <LineChart
              accessibilityLayer
              data={data}
              margin={{
                left: 12,
                right: 12,
              }}
            >
              <CartesianGrid vertical={false} />
              <XAxis
                dataKey="timestamp"
                tickLine={false}
                axisLine={false}
                tickMargin={8}
                tickFormatter={(value) => new Date(value).toLocaleDateString()}
              />
              <ChartTooltip
                cursor={false}
                content={<ChartTooltipContent hideLabel />}
              />
              <Line
                dataKey="perf"
                type="linear"
                strokeWidth={2}
                stroke="var(--color-perf)"
                dot={false}
              />
              <Line
                dataKey="average"
                type="linear"
                strokeWidth={2}
                stroke="var(--color-average)"
                dot={false}
              />
            </LineChart>
          </ChartContainer>
        </ResponsiveContainer>
      </CardContent>
    </Card>
  );
}

export default MetricsView;
