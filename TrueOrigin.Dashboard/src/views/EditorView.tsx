import { useSearchParams } from "react-router-dom";
import { useEffect, useState } from "react";
import { MetricsView, MetricsViewProps } from "./MetricsView";
import { Calendar } from "../components/ui/calendar";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "../components/ui/popover";
import { Button } from "../components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../components/ui/select";
import { format } from "date-fns";
import ApiResponse from "@/models/ApiResponse";

const defaultFrom = new Date(Date.now() - 1000 * 60 * 60 * 2).toISOString(); // 2 hours ago
const defaultTo = new Date().toISOString();

interface MetricsClass {
  id: number;
  namespace: string;
  topic: string;
}

export default function EditorView() {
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
    searchParams.get("resolution") ?? "1m"
  );
  const [aggregation, setAggregation] = useState(
    searchParams.get("aggregation") ?? "avg"
  );
  const [metricsClassList, setMetricsClassList] = useState<MetricsClass[]>([]);
  const [metricsClassId, setMetricsClassId] = useState<string>("");
  const metricsClass = metricsClassList.find(
    (m) => m.id.toString() === metricsClassId
  );
  console.log(metricsClass);

  useEffect(() => {
    const nextParams = new URLSearchParams({
      from: from.toISOString(),
      to: to.toISOString(),
      resolution,
      aggregation,
    });
    setSearchParams(nextParams);
  }, [from, to, resolution, aggregation]);

  const metricProps: MetricsViewProps = {
    from,
    to,
    resolution: resolution as "1m" | "1h" | "1d",
    aggregation: aggregation as "min" | "max" | "avg",
    metrics: [
      {
        namespace: "agents",
        topic: "profit",
        label: "Agent Profit",
      },
    ],
  };

  useEffect(() => {
    const controller = new AbortController();
    const fetchData = async () => {
      try {
        const res = await fetch("https://localhost:7177/api/metrics", {
          signal: controller.signal,
        });
        const json = (await res.json()) as ApiResponse<MetricsClass[]>;
        if (json.success) {
          console.log(json.data);
          setMetricsClassList(json.data);
          if (json.data) {
            setMetricsClassId(json.data[0].id.toString());
          }
        } else {
          console.error(json.error);
        }
      } catch (err) {
        if (err instanceof DOMException && err.name !== "AbortError") {
          return;
        }
        console.error(err);
      }
    };

    fetchData();
    return () => controller.abort();
  }, []);

  return (
    <div className="p-4 space-y-6">
      <div className="flex gap-4 items-end">
        <div>
          <label className="block text-sm font-medium">Metrics class</label>
          <Select
            value={metricsClassId ?? ""}
            onValueChange={setMetricsClassId}
          >
            <SelectTrigger className="w-[300px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {metricsClassList.map((metricClass) => (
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
                    setFrom(date);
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
              <SelectItem value="1h">1h</SelectItem>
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
              <SelectItem value="avg">avg</SelectItem>
            </SelectContent>
          </Select>
        </div>
      </div>
      <MetricsView {...metricProps} />
    </div>
  );
}
