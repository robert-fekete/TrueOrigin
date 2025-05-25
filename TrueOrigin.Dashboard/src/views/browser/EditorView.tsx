import { useSearchParams } from "react-router-dom";
import { useEffect, useMemo, useState } from "react";
import { MetricsView, MetricsViewProps } from "../metrics/MetricsView";
import { Calendar } from "@/components/ui/calendar";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { format } from "date-fns";
import MetricTopic from "@/models/metrics/MetricTopic";
import MetricsClient from "@/models/metrics/MetricsClient";
import { MultiSelect } from "@/components/ui/custom/multi-select";

const defaultFrom = new Date(
  Date.now() - 1000 * 60 * 60 * 24 * 20
).toISOString(); // 20 days ago
const defaultTo = new Date().toISOString();

export default function EditorView() {
  const metricsClient = new MetricsClient();
  const [searchParams, setSearchParams] = useSearchParams();

  const [fromOpen, setFromOpen] = useState<boolean>(false);
  const [toOpen, setToOpen] = useState<boolean>(false);
  const [from, setFrom] = useState<Date>(
    new Date(searchParams.get("from") ?? defaultFrom)
  );
  const [to, setTo] = useState<Date>(
    new Date(searchParams.get("to") ?? defaultTo)
  );
  const [resolution, setResolution] = useState(
    searchParams.get("resolution") ?? "1h"
  );
  const [aggregation, setAggregation] = useState(
    searchParams.get("aggregation") ?? "count"
  );
  const [metricTopicList, setMetricTopicList] = useState<MetricTopic[]>([]);
  const [metricTopicId, setMetricTopicId] = useState<string>("");
  let [selectedDimensionIds, selectDimensionIds] = useState<string[]>([]);
  const metricTopic = metricTopicList.find(
    (m) => m.id.toString() === metricTopicId
  );

  useEffect(updateSearchParams, [from, to, resolution, aggregation]);
  useEffect(fetchMetricsTopics, []);
  const allDimensions = useMemo(
    () => metricTopic?.definitions ?? [],
    [metricTopicId]
  );
  useEffect(() => {
    selectDimensionIds(allDimensions.map((d) => d.id.toString()));
  }, [allDimensions]);

  const metricProps: MetricsViewProps = {
    from,
    to,
    resolution: resolution as "1m" | "5m" | "1h" | "12h" | "1d",
    aggregation: aggregation as "min" | "max" | "sum" | "count" | "average",
    metricSelection: {
      id: Number(metricTopicId),
      dimensionIds: selectedDimensionIds.map((id) => Number(id)),
    },
  };

  const component = (
    <div className="p-4 space-y-6">
      <div className="flex gap-4 items-end">
        <div>
          <label className="block text-sm font-medium">Metric name</label>
          <Select value={metricTopicId ?? ""} onValueChange={setMetricTopicId}>
            <SelectTrigger className="w-[300px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {metricTopicList.map((metricClass) => (
                <SelectItem
                  key={metricClass.id}
                  value={metricClass.id.toString()}
                >
                  {`${metricClass.namespace}\\${metricClass.topic}`}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <div>
          <label className="block text-sm font-medium">Dimensions</label>
          <MultiSelect
            values={selectedDimensionIds ?? []}
            onValueChange={selectDimensionIds}
            options={
              allDimensions.map((d, idx) => ({
                label: `instance:<${d.instance}>, type:<${d.type}>`,
                value: d.id.toString(),
              })) ?? []
            }
            placeholder="Select dimension"
            animation={0}
            maxCount={0}
            hideSearch={true}
            hideButtons={true}
          />
        </div>
        <div className="flex flex-col gap-1">
          <label className="text-sm font-medium">From</label>
          <Popover open={fromOpen} onOpenChange={setFromOpen}>
            <PopoverTrigger asChild>
              <Button
                variant="outline"
                className="w-[200px] justify-start text-left"
              >
                {format(from, "yyyy-MM-dd HH:mm")}
              </Button>
            </PopoverTrigger>
            <PopoverContent className="w-auto p-0">
              <Calendar
                mode="single"
                selected={from}
                onSelect={(date) => {
                  if (date) {
                    setFrom(date);
                    setFromOpen(false);
                  }
                }}
                initialFocus
              />
            </PopoverContent>
          </Popover>
        </div>

        <div className="flex flex-col gap-1">
          <label className="text-sm font-medium">To</label>
          <Popover open={toOpen} onOpenChange={setToOpen}>
            <PopoverTrigger asChild>
              <Button
                variant="outline"
                className="w-[200px] justify-start text-left"
              >
                {format(to, "yyyy-MM-dd HH:mm")}
              </Button>
            </PopoverTrigger>
            <PopoverContent className="w-auto p-0">
              <Calendar
                mode="single"
                selected={to}
                onSelect={(date) => {
                  if (date) {
                    setTo(date);
                    setToOpen(false);
                  }
                }}
                initialFocus
              />
            </PopoverContent>
          </Popover>
        </div>

        <div>
          <label className="block text-sm font-medium">Resolution</label>
          <Select value={resolution} onValueChange={setResolution}>
            <SelectTrigger className="w-[100px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="1m">1m</SelectItem>
              <SelectItem value="5m">5m</SelectItem>
              <SelectItem value="1h">1h</SelectItem>
              <SelectItem value="12h">12h</SelectItem>
              <SelectItem value="1d">1d</SelectItem>
            </SelectContent>
          </Select>
        </div>

        <div>
          <label className="block text-sm font-medium">Aggregation</label>
          <Select value={aggregation} onValueChange={setAggregation}>
            <SelectTrigger className="w-[100px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="min">min</SelectItem>
              <SelectItem value="max">max</SelectItem>
              <SelectItem value="count">count</SelectItem>
              <SelectItem value="sum">sum</SelectItem>
              <SelectItem value="average">average</SelectItem>
            </SelectContent>
          </Select>
        </div>
      </div>
      <MetricsView {...metricProps} />
    </div>
  );

  function updateSearchParams() {
    const nextParams = new URLSearchParams({
      from: from.toISOString(),
      to: to.toISOString(),
      resolution,
      aggregation,
    });
    setSearchParams(nextParams);
  }

  function fetchMetricsTopics() {
    const controller = new AbortController();
    const fetchData = async () => {
      try {
        const res = await metricsClient.FetchAllTopics(controller.signal);
        setMetricTopicList(res);
        if (res) {
          setMetricTopicId(res[0].id.toString());
        }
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

  return component;
}
