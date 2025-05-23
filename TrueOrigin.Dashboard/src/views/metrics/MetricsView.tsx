import { useEffect, useMemo, useState } from "react";
import {
  LineChart,
  Line,
  XAxis,
  YAxis,
  Tooltip,
  ResponsiveContainer,
  CartesianGrid,
  Legend,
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
  ChartLegend,
  ChartLegendContent,
  ChartTooltip,
  ChartTooltipContent,
} from "@/components/ui/chart";
import MetricsClient from "@/models/metrics/MetricsClient";
import MetricSelection from "./MetricSelection";
import MetricData from "@/models/metrics/MetricData";
import MetricQuery from "@/models/metrics/MetricQuery";
import { format } from "date-fns";

export interface MetricsViewProps {
  from: Date;
  to: Date;
  resolution: "1m" | "1h" | "1d";
  aggregation: "min" | "max" | "sum" | "count" | "average";
  metricSelection: MetricSelection;
}

const metricsClient = new MetricsClient();

export function MetricsView({
  from,
  to,
  resolution,
  aggregation,
  metricSelection,
}: MetricsViewProps) {
  const [rawData, setRawData] = useState<MetricData[]>([]);
  const [displayData, setDisplayData] = useState<{}[]>([]);
  const [chartConfig, setChartConfig] = useState<ChartConfig>({});

  const query = useMemo(
    () =>
      ({
        from: from.toISOString(),
        to: to.toISOString(),
        metricDefinitionId: metricSelection.id,
        dimensionsId: metricSelection.dimensionsId,
        resolution: `Size${resolution}`,
      } as MetricQuery),
    [from, to, metricSelection.id, metricSelection.dimensionsId, resolution]
  );

  useEffect(loadMetricData, [query]);
  useEffect(groupData, [rawData, aggregation]);

  return (
    <Card>
      <CardContent className="p-4">
        <ResponsiveContainer width="100%" height="100%">
          <ChartContainer config={chartConfig}>
            <LineChart
              accessibilityLayer
              data={displayData}
              margin={{
                left: 12,
                right: 12,
              }}
            >
              <CartesianGrid
                strokeDasharray="7 10"
                strokeWidth="1.5"
                vertical={false}
              />
              <XAxis
                dataKey="milliseconds"
                tickMargin={8}
                tickFormatter={(value) => formatLabel(value)}
                scale="time"
                type="number"
                domain={["auto", "auto"]}
              />
              <YAxis
                domain={[(min: any) => min * 0.95, (max: any) => max * 1.05]}
                tickCount={10}
                scale="linear"
                type="number"
                tickMargin={10}
                interval="equidistantPreserveStart"
                tickFormatter={(value) => value.toLocaleString()}
              />
              <ChartTooltip
                cursor={true}
                content={
                  <ChartTooltipContent
                    labelKey="milliseconds"
                    labelFormatter={(value) => formatLabel(value)}
                  />
                }
              />

              {Object.entries(chartConfig).map(([key, config]) => {
                return (
                  <Line
                    key={key}
                    dataKey={key}
                    type="linear"
                    strokeWidth={2}
                    stroke={`var(--color-${key})`}
                    // stroke={`red`}
                    // strokeDasharray="7 5"
                    // strokeDasharray="1 3"
                    dot={false}
                  />
                );
              })}
              <ChartLegend content={<ChartLegendContent />} />
            </LineChart>
          </ChartContainer>
        </ResponsiveContainer>
      </CardContent>
    </Card>
  );

  function formatLabel(milliseconds: number): string {
    const date = new Date(milliseconds);
    if (date.getHours() == 0 && date.getMinutes() == 0) {
      return format(date, "yyyy/MM/dd");
    } else {
      return format(date, "yyyy/MM/dd HH:mm");
    }
  }

  function groupData() {
    let ignore = false;
    const grouped = new Map<number, Record<string, any>>();
    const chartConfigMap = new Map<string, Record<string, string>>();

    //console.log(rawData);
    let iter = 1;
    for (const dataPoint of rawData) {
      if (dataPoint.type === "Size") {
        continue;
      }
      if (ignore) {
        return;
      }
      if (!grouped.has(dataPoint.timestamp.getTime())) {
        grouped.set(dataPoint.timestamp.getTime(), {
          timestamp: dataPoint.timestamp,
          milliseconds: dataPoint.timestamp.getTime(),
        });
      }
      const label = `${dataPoint.instance}/${dataPoint.type}`;
      const name = slugify(label);
      if (!chartConfigMap.has(name)) {
        chartConfigMap.set(name, {
          label: label,
          color: `var(--chart-${iter})`,
        });

        if (iter < 5) {
          iter = iter + 1;
        }
      }
      grouped.get(dataPoint.timestamp.getTime())![name] =
        dataPoint[aggregation];
    }

    if (!ignore) {
      const items = Array.from(grouped.values());
      // console.log(items);
      setDisplayData(items);
      //console.log(chartConfigMap);

      const config: ChartConfig = {};

      for (const [key, value] of chartConfigMap.entries()) {
        config[key] = {
          label: value.label,
          color: value.color,
        };
      }
      // console.log(config);
      setChartConfig(config);
    }

    return () => {
      ignore = true;
    };
  }

  function loadMetricData() {
    const controller = new AbortController();
    const fetchData = async () => {
      try {
        const res = await metricsClient.FetchMetrics(query, controller.signal);
        //console.log(res);
        setRawData(res);
      } catch (err) {
        if (err instanceof DOMException && err.name === "AbortError") {
          return;
        }
        console.error(err);
      }
    };

    fetchData();
    return () => controller.abort();
  }

  function slugify(str: string) {
    return str.trim().toLowerCase().replace("/", "-").replace(/\s+/g, "-");
  }
}
export default MetricsView;
