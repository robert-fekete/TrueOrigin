import { useSearchParams } from "react-router-dom";
import { useEffect, useMemo, useState } from "react";
import { MetricsView, MetricsViewProps } from "../metrics/MetricsView";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import MetricTopic from "@/models/metrics/MetricTopic";
import MetricsClient from "@/models/metrics/MetricsClient";
import { MultiSelect } from "@/components/ui/custom/multi-select";
import { Resolution } from "@/models/metrics/Resolution";
import { Aggregation, AllAggregations } from "@/models/metrics/Aggregation";
import DateAndResolutionPicker from "../helpers/DateAndResolutionPicker";
import { Button } from "@/components/ui/button";
import { toast } from "sonner";

export default function EditorView() {
  const metricsClient = new MetricsClient();

  const [selectedPreset, setSelectedPreset] = useState<string | undefined>("last_3_days");

  const [searchParams, setSearchParams] = useSearchParams();

  const [from, setFrom] = useState<Date>(new Date(searchParams.get("from") ?? new Date()));
  const [to, setTo] = useState<Date>(new Date(searchParams.get("to") ?? new Date()));
  const [resolution, setResolution] = useState<Resolution>((searchParams.get("resolution") as Resolution) ?? "1m");
  const [aggregation, setAggregation] = useState(searchParams.get("aggregation") ?? "sum");
  const [namespace, setNamespace] = useState<string>(searchParams.get("namespace") ?? "");
  const [topic, setTopic] = useState<string>(searchParams.get("topic") ?? "");
  const [metricTopicList, setMetricTopicList] = useState<MetricTopic[]>([]);
  let [selectedDimensionIds, setSelectDimensionIds] = useState<string[]>([]);
  const selectedMetricTopic = metricTopicList.find((m) => m.namespace === namespace && m.topic == topic);

  const metricProps: MetricsViewProps = {
    client: metricsClient,
    from,
    to,
    resolution: resolution as Resolution,
    aggregation: aggregation as Aggregation,
    metricSelection: {
      id: selectedMetricTopic?.id,
      dimensionIds: selectedDimensionIds.map((id) => Number(id)),
    },
  };

  const isPropsValid = selectedMetricTopic !== undefined && selectedDimensionIds.length > 0;

  if (isPropsValid) {
    //console.log(`id: ${selectedMetricTopic.id}, dimensionIds: ${selectedDimensionIds}`);
  }
  useEffect(updateSearchParams, [from, to, resolution, aggregation, namespace, topic]);
  useEffect(fetchMetricsTopics, []);
  const allDimensions = useMemo(() => selectedMetricTopic?.dimensions ?? [], [selectedMetricTopic?.id]);
  const allNamespaces = useMemo(
    () => Array.from(new Set(metricTopicList?.map((t) => t.namespace) ?? [])),
    [metricTopicList]
  );
  const allTopics = useMemo(
    () => Array.from(new Set(metricTopicList?.filter((t) => t.namespace == namespace)?.map((t) => t.topic) ?? [])),
    [namespace, metricTopicList]
  );
  useEffect(() => setTopic(allTopics[0] ?? ""), [allTopics]);
  useEffect(() => {
    if (selectedMetricTopic !== undefined && allDimensions.length > 0) {
      setSelectDimensionIds(allDimensions.map((d) => d.id.toString()));
    }
  }, [allDimensions]);

  const component = (
    <div className="p-4 space-y-6 select-none">
      <div className="flex gap-4 items-end">
        <div>
          <label className="block text-sm font-medium">Namespace</label>
          <Select value={namespace ?? ""} onValueChange={setNamespace}>
            <SelectTrigger className="w-[180px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {allNamespaces.map((ns) => (
                <SelectItem key={ns} value={ns}>
                  {ns}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <div>
          <label className="block text-sm font-medium">Metric name</label>
          <Select value={topic ?? ""} onValueChange={setTopic}>
            <SelectTrigger className="w-[220px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {allTopics.map((t) => (
                <SelectItem key={t} value={t}>
                  {t}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <div>
          <label className="block text-sm font-medium">Dimensions</label>
          <MultiSelect
            values={selectedDimensionIds ?? []}
            onValueChange={setSelectDimensionIds}
            options={
              allDimensions.map((d, idx) => ({
                label: d.dimensions,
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

        <div>
          <label className="block text-sm font-medium">Aggregation</label>
          <Select value={aggregation} onValueChange={setAggregation}>
            <SelectTrigger className="w-[100px]">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectContent>
                {AllAggregations.map((agg) => (
                  <SelectItem value={agg} key={agg}>
                    {agg}
                  </SelectItem>
                ))}
              </SelectContent>
            </SelectContent>
          </Select>
        </div>

        <div>
          <Button
            className="cursor-pointer"
            variant="outline"
            onClick={async (e) => await exportSelection()}
            disabled={selectedMetricTopic === undefined}
          >
            Export
          </Button>
        </div>
      </div>
      {isPropsValid && (
        <MetricsView
          setFrom={setFrom}
          setTo={setTo}
          resetPreset={() => setSelectedPreset(undefined)}
          {...metricProps}
        />
      )}
    </div>
  );

  async function exportSelection() {
    const selection = {
      aggregation: aggregation,
      selection: {
        id: selectedMetricTopic!.id,
        dimensionIds: selectedDimensionIds.map((id) => Number(id)),
      },
      description: {
        title: "",
        description: "",
      },
    };

    const config = objectToCode(selection);
    console.log(config);
    //await navigator.clipboard.writeText(config);
    fallbackCopy(config);

    toast.success("Config was copied to the clipboard", {
      position: "top-right",
    });
  }

  function objectToCode(obj: any) {
    return JSON.stringify(obj, null, 2)
      .replace(/"([a-zA-Z_$][a-zA-Z0-9_$]*)"\s*:/g, "$1:")
      .replace(/\n/g, "\n      ");
  }

  function fallbackCopy(text: string) {
    // Need to use fallback as I am not running HTTPS
    const textArea = document.createElement("textarea");
    textArea.value = text;
    textArea.style.position = "fixed";
    textArea.style.left = "-999999px";
    textArea.style.top = "-999999px";
    document.body.appendChild(textArea);
    textArea.focus();
    textArea.select();

    try {
      document.execCommand("copy");
    } catch (err) {
      console.error("Fallback copy failed:", err);
    }

    document.body.removeChild(textArea);
  }

  function updateSearchParams() {
    const nextParams = new URLSearchParams({
      from: from.toISOString(),
      to: to.toISOString(),
      resolution,
      aggregation,
      namespace,
      topic,
    });
    setSearchParams(nextParams);
  }

  function fetchMetricsTopics() {
    const controller = new AbortController();
    const fetchData = async () => {
      try {
        const res = await metricsClient.fetchEnabledTopics(controller.signal);
        setMetricTopicList(res);
        if (res) {
          let searchParamNamespace = searchParams.get("namespace");
          if (!searchParamNamespace) {
            searchParamNamespace = res[0].namespace;
          }
          let searchParamTopic = searchParams.get("topic");
          if (!searchParamTopic) {
            searchParamTopic = res[0].topic;
          }
          setNamespace(searchParamNamespace);
          setTopic(searchParamTopic);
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
