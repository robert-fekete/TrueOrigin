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
import { Resolution } from "@/models/metrics/Resolution";
import { Aggregation } from "@/models/metrics/Aggregation";
import MetricDescription from "./MetricDescription";
import LinePropsGenerator from "./LinePropsGenerator";

export interface MetricsViewProps {
  client: MetricsClient;
  from: Date;
  to: Date;
  resolution: Resolution;
  aggregation: Aggregation;
  metricSelection: MetricSelection;
  description?: MetricDescription;
}

export function MetricsView({
  client,
  from,
  to,
  resolution,
  aggregation,
  metricSelection,
  description,
}: MetricsViewProps) {
  const [rawData, setRawData] = useState<MetricData[]>([]);

  useEffect(loadMetricData, [
    from,
    to,
    metricSelection.id,
    metricSelection.dimensionIds,
    resolution,
  ]);
  const [displayData, chartConfig] = useMemo(groupData, [rawData, aggregation]);

  return (
    <Card className="flex flex-grow flex-col m max-h-[100vh]">
      <CardHeader>
        {description && (
          <>
            <CardTitle>{description.title}</CardTitle>
            <CardDescription>{description.description}</CardDescription>
          </>
        )}
      </CardHeader>
      <CardContent className="p-4 flex flex-grow flex-col max-h-[100vh]">
        <ResponsiveContainer
          width="100%"
          // height="100%"
          className="flex flex-grow flex-col max-h-[100vh]"
        >
          <ChartContainer
            config={chartConfig as ChartConfig}
            className="max-h-[75vh]"
          >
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
                    strokeWidth={2.5}
                    stroke={`var(--color-${key})`}
                    {...config.lineProps}
                    dot={{
                      strokeWidth: 2,
                      r: 1,
                    }}
                    activeDot={{
                      strokeWidth: 0,
                    }}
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

  function groupData(): [
    Record<string, any>[],
    Record<string, Record<string, any>>
  ] {
    const grouped = new Map<number, Record<string, any>>();
    const chartConfig: Record<string, Record<string, any>> = {};
    const linePropsGenerator = new LinePropsGenerator();

    //console.log(rawData);
    let iter = 1;
    for (const dataPoint of rawData) {
      if (!grouped.has(dataPoint.timestamp.getTime())) {
        grouped.set(dataPoint.timestamp.getTime(), {
          timestamp: dataPoint.timestamp,
          milliseconds: dataPoint.timestamp.getTime(),
        });
      }
      const label = `${dataPoint.instance}/${dataPoint.type}`;
      const name = slugify(label);
      if (chartConfig[name] === undefined) {
        chartConfig[name] = {
          label: label,
          lineProps: linePropsGenerator.getNextLineProps(),
        };
      }
      grouped.get(dataPoint.timestamp.getTime())![name] =
        dataPoint[aggregation];
    }

    const items = Array.from(grouped.values());
    // console.log(items);
    //console.log(chartConfigMap);

    return [items, chartConfig];
  }

  function loadMetricData() {
    const query = {
      from: from.toISOString(),
      to: to.toISOString(),
      metricDefinitionId: metricSelection.id,
      dimensionIds: metricSelection.dimensionIds,
      resolution: `Size${resolution}`,
    } as MetricQuery;

    const controller = new AbortController();
    const fetchData = async () => {
      try {
        const res = await client.fetchMetrics(query, controller.signal);
        //console.log(res);
        setRawData(res);
        console.log(res);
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
