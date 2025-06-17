import { useEffect, useMemo, useRef, useState } from "react";
import { LineChart, Line, XAxis, YAxis, ResponsiveContainer, CartesianGrid, ReferenceArea } from "recharts";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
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
import { toZonedTime, format } from "date-fns-tz";
import { Resolution } from "@/models/metrics/Resolution";
import { Aggregation } from "@/models/metrics/Aggregation";
import MetricDescription from "./MetricDescription";
import LinePropsGenerator from "./LinePropsGenerator";
import { ChartLegendLabel } from "./ChartLegendLabel";

export interface MetricsViewProps {
  client: MetricsClient;
  from: Date;
  setFrom?: (from: Date) => void;
  to: Date;
  setTo?: (to: Date) => void;
  resetPreset?: () => void;
  resolution: Resolution;
  aggregation: Aggregation;
  metricSelection: MetricSelection;
  description?: MetricDescription;
}

export function MetricsView({
  client,
  from,
  setFrom,
  to,
  setTo,
  resetPreset,
  resolution,
  aggregation,
  metricSelection,
  description,
}: MetricsViewProps) {
  const positionDelta = 25;
  const [rawData, setRawData] = useState<MetricData[]>([]);

  const [previousLeftPos, setPreviousLeftPos] = useState<number | null>(null);
  const [refArea, setRefArea] = useState<{
    left: number | null;
    right: number | null;
  }>({ left: null, right: null });
  const isDragging = useRef(false);

  useEffect(loadMetricData, [from, to, metricSelection.id, metricSelection.dimensionIds, resolution]);
  const [displayData, chartConfig] = useMemo(groupData, [rawData, aggregation]);

  return (
    <Card onMouseUp={cancelSelection}>
      <CardHeader>
        {description && (
          <>
            <CardTitle>{description.title}</CardTitle>
            <CardDescription>{description.description}</CardDescription>
          </>
        )}
      </CardHeader>
      <CardContent className="p-4">
        <ResponsiveContainer
          width="100%"
          // height="100%"
          className="flex flex-grow flex-col select-none"
        >
          <ChartContainer config={chartConfig as ChartConfig} className="max-h-[72.3vh]">
            <LineChart
              accessibilityLayer
              data={displayData}
              margin={{
                left: 12,
                right: 12,
              }}
              onMouseDown={handleMouseDown}
              onMouseMove={handleMouseMove}
              onMouseUp={handleMouseUp}
            >
              <CartesianGrid strokeDasharray="7 10" strokeWidth="1.5" vertical={false} />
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
                content={<ChartTooltipContent labelKey="milliseconds" labelFormatter={(value) => formatLabel(value)} />}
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

              {refArea.left !== null && refArea.right !== null && (
                <ReferenceArea x1={refArea.left} x2={refArea.right} strokeOpacity={0.3} />
              )}
              <ChartLegend
                content={
                  <ChartLegendContent
                    labelFormatter={(e) => {
                      //console.log(e);
                      return <ChartLegendLabel value={e} hideDimensions={metricSelection.hiddenDimensions} />;
                    }}
                  />
                }
              />
            </LineChart>
          </ChartContainer>
        </ResponsiveContainer>
      </CardContent>
    </Card>
  );

  function handleMouseDown(e: any) {
    setPreviousLeftPos(e.chartX);
    if (e && e.activeLabel) {
      setRefArea({ left: e.activeLabel, right: null });
      isDragging.current = true;
    }
  }

  function handleMouseMove(e: any) {
    if (previousLeftPos && Math.abs(e.chartX - previousLeftPos) < positionDelta) {
      return;
    }

    if (isDragging.current && e && e.activeLabel) {
      setRefArea((prev) => ({ left: prev.left, right: e.activeLabel }));
    }
  }

  function handleMouseUp(e: any) {
    if (previousLeftPos && Math.abs(e.chartX - previousLeftPos) < positionDelta) {
      return;
    }

    setPreviousLeftPos(null);

    if (
      !isDragging.current ||
      refArea.left === null ||
      refArea.right === null
      // || refArea.right <= refArea.left
    ) {
      isDragging.current = false;
      setRefArea({ left: null, right: null });
      return;
    }

    const left = Math.min(refArea.left, refArea.right);
    const right = Math.max(refArea.left, refArea.right);
    console.log([left, right]);

    if (setFrom && setTo && resetPreset) {
      setFrom(new Date(left));
      setTo(new Date(right));
      resetPreset();
    }

    isDragging.current = false;
    setRefArea({ left: null, right: null });
  }

  function cancelSelection() {
    isDragging.current = false;
    setRefArea({ left: null, right: null });
  }

  function formatLabel(milliseconds: number): string {
    const date = new Date(milliseconds);
    const utc = toZonedTime(date, "UTC");
    if (date.getHours() == 0 && date.getMinutes() == 0) {
      return format(utc, "yyyy/MM/dd", { timeZone: "UTC" });
    } else {
      return format(utc, "yyyy/MM/dd HH:mm", { timeZone: "UTC" });
    }
  }

  function groupData(): [Record<string, any>[], Record<string, Record<string, any>>] {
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
      const label = dataPoint.dimensions;
      const name = slugify(label);
      if (chartConfig[name] === undefined) {
        chartConfig[name] = {
          label: label,
          lineProps: linePropsGenerator.getNextLineProps(),
        };
      }
      grouped.get(dataPoint.timestamp.getTime())![name] = dataPoint[aggregation];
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
