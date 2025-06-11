import { Accordion, AccordionContent, AccordionItem, AccordionTrigger } from "@/components/ui/accordion";
import { useEffect, useMemo, useState } from "react";
import MetricTopic from "@/models/metrics/MetricTopic";
import MetricsClient from "@/models/metrics/MetricsClient";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Switch } from "@/components/ui/switch";
import MetricDimensions from "@/models/metrics/MetricDimensions";

export default function BrowserView() {
  const metricsClient = new MetricsClient();

  const [query, setQuery] = useState("");
  const [metricTopicList, setMetricTopicList] = useState<MetricTopic[]>([]);
  const filteredList = useMemo(() => filterMetrics(), [query, metricTopicList]);
  const [namespace, setNamespace] = useState<string[]>([]);
  const [topic, setTopic] = useState<string[]>([]);

  useEffect(() => {
    setNamespace(query === "" ? [] : filteredList.map((t) => `namespace-${t.namespace}`));
    setTopic([]);
  }, [query]);

  const groupedMetrics = filteredList.reduce((acc, metric) => {
    if (!acc[metric.namespace]) {
      acc[metric.namespace] = [];
    }
    acc[metric.namespace].push(metric);
    return acc;
  }, {} as Record<string, MetricTopic[]>);

  useEffect(fetchMetricsTopics, []);

  const component = (
    <div className="w-full max-w-4xl mx-auto p-4">
      <h2 className="text-2xl font-bold mb-4">Metrics Configuration</h2>
      <Input placeholder="Search topics..." value={query} onChange={(e) => setQuery(e.target.value)} />

      {/* Namespace level accordion */}
      <Accordion
        type="multiple"
        className="w-full"
        onValueChange={(e) => {
          if (query === "") {
            setNamespace(e.slice(-1, undefined));
            setTopic([]);
          }
        }}
        value={namespace}
      >
        {Object.entries(groupedMetrics).map(([namespace, namespaceMetrics]) => (
          <AccordionItem key={namespace} value={`namespace-${namespace}`}>
            <AccordionTrigger className="text-lg font-semibold cursor-pointer">
              <div className="flex items-center gap-2">
                {namespace}
                <Badge variant="outline" className="text-xs border-neutral-600">
                  {namespaceMetrics.length} metrics
                </Badge>
                {namespaceMetrics.some((m) => m.disabled) && (
                  <Badge variant="outline" className="text-xs border-neutral-600">
                    {namespaceMetrics.reduce((acc, metric) => (acc += metric.disabled ? 1 : 0), 0)} disabled
                  </Badge>
                )}
              </div>
            </AccordionTrigger>
            <AccordionContent className="pb-0">
              {/* Metrics level accordion */}
              <Accordion
                type="multiple"
                className="w-full pl-4 divide-solid divide-neutral-600"
                onValueChange={(e) => setTopic(e.slice(-1, undefined))}
                value={topic}
              >
                {namespaceMetrics.map((metric) => (
                  <AccordionItem
                    key={`${metric.namespace}-${metric.topic}`}
                    value={`metric-${metric.namespace}-${metric.topic}`}
                    className="relative"
                  >
                    <AccordionTrigger
                      className={`text-base ${metric.disabled ? "opacity-50 cursor-not-allowed" : "cursor-pointer"}`}
                      disabled={metric.disabled}
                    >
                      <div className="flex items-center gap-3 w-full">
                        <span className="flex-1 text-left">
                          {metric.topic}
                          {metric.disabled ? (
                            <Badge variant="secondary" className="ml-2 text-xs">
                              Disabled
                            </Badge>
                          ) : (
                            metric.dimensions.some((m) => m.disabled) && (
                              <Badge variant="outline" className="text-xs ml-3 border-neutral-600">
                                {metric.dimensions.reduce((acc, metric) => (acc += metric.disabled ? 1 : 0), 0)}{" "}
                                disabled
                              </Badge>
                            )
                          )}
                        </span>
                      </div>
                    </AccordionTrigger>
                    <div className="absolute right-8 top-4 transform flex items-center gap-2 z-10">
                      <Switch checked={!metric.disabled} onCheckedChange={() => toggleMetricDisabled(metric)} />
                    </div>
                    <AccordionContent className="pb-2 mr-6">
                      <div className="pl-4 space-y-2">
                        {metric.dimensions.map((dimension) => (
                          <div
                            key={dimension.id}
                            className={`flex items-center justify-between p-2 rounded border border-neutral-600 ${
                              dimension.disabled ? "opacity-50 bg-muted/30" : "bg-background"
                            }`}
                          >
                            <span className="text-sm font-mono">
                              {dimension.dimensions}
                              {dimension.disabled && (
                                <Badge variant="outline" className="ml-2 text-xs">
                                  Disabled
                                </Badge>
                              )}
                            </span>
                            <div className="flex items-center gap-2">
                              <Switch
                                checked={!dimension.disabled}
                                onCheckedChange={() => toggleDimensionDisabled(dimension)}
                              />
                            </div>
                          </div>
                        ))}
                      </div>
                    </AccordionContent>
                  </AccordionItem>
                ))}
              </Accordion>
            </AccordionContent>
          </AccordionItem>
        ))}
      </Accordion>
    </div>
  );

  async function toggleMetricDisabled(disabledMetric: MetricTopic) {
    // console.log(filteredList.find((t) => t.namespace == namespace && t.topic == topic));
    // console.log(metricTopicList.find((t) => t.namespace == namespace && t.topic == topic));
    const controller = new AbortController();
    await metricsClient.toggleTopicDisabled(disabledMetric.id, controller.signal);

    setMetricTopicList((prev) =>
      prev.map((metric) =>
        metric.namespace === disabledMetric.namespace && metric.topic === disabledMetric.topic
          ? { ...metric, disabled: !metric.disabled }
          : metric
      )
    );
  }

  async function toggleDimensionDisabled(disabledDimension: MetricDimensions) {
    const controller = new AbortController();
    await metricsClient.toggleDimensionsDisabled(disabledDimension.id, controller.signal);

    setMetricTopicList((prev) =>
      prev.map((metric) =>
        metric.id === disabledDimension.topicId
          ? {
              ...metric,
              dimensions: metric.dimensions.map((dim) =>
                dim.id === disabledDimension.id ? { ...dim, disabled: !dim.disabled } : dim
              ),
            }
          : metric
      )
    );
  }

  function filterMetrics(): MetricTopic[] {
    if (query == "") {
      return metricTopicList;
    }
    const filteredMetrics = metricTopicList
      .map((metric) => {
        const topicMatches =
          query === "#disabled"
            ? metric.disabled || metric.dimensions.some((d) => d.disabled)
            : metric.namespace.toLowerCase().includes(query.toLowerCase()) ||
              metric.topic.toLowerCase().includes(query.toLowerCase());

        if (topicMatches) {
          return metric;
        }
        return null;
      })
      .filter(Boolean) as MetricTopic[];

    return filteredMetrics;
  }

  function fetchMetricsTopics() {
    const controller = new AbortController();
    const fetchData = async () => {
      try {
        const res = await metricsClient.fetchAllTopics(controller.signal);
        setMetricTopicList(res);
      } catch (err) {
        if (err instanceof DOMException && err.name !== "AbortError") {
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
