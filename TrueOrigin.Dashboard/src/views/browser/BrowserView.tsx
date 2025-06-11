import { Accordion, AccordionContent, AccordionItem, AccordionTrigger } from "@/components/ui/accordion";
import { useEffect, useState } from "react";
import MetricTopic from "@/models/metrics/MetricTopic";
import MetricsClient from "@/models/metrics/MetricsClient";
import { Input } from "@/components/ui/input";
import { stringify } from "querystring";
import { Badge } from "@/components/ui/badge";
import { Switch } from "@/components/ui/switch";

export default function BrowserView() {
  const metricsClient = new MetricsClient();

  const [query, setQuery] = useState("");
  const [metricTopicList, setMetricTopicList] = useState<MetricTopic[]>([]);
  const filteredList = filterMetrics();

  const groupedMetrics = metricTopicList.reduce((acc, metric) => {
    if (!acc[metric.namespace]) {
      acc[metric.namespace] = [];
    }
    acc[metric.namespace].push(metric);
    return acc;
  }, {} as Record<string, MetricTopic[]>);

  const toggleMetricDisabled = (namespace: string, topic: string) => {
    setMetricTopicList((prev) =>
      prev.map((metric) =>
        metric.namespace === namespace && metric.topic === topic ? { ...metric, disabled: !metric.disabled } : metric
      )
    );
  };

  const toggleDimensionDisabled = (namespace: string, topic: string, dimensionId: Number) => {
    setMetricTopicList((prev) =>
      prev.map((metric) =>
        metric.namespace === namespace && metric.topic === topic
          ? {
              ...metric,
              dimensions: metric.dimensions.map((dim) =>
                dim.id === dimensionId ? { ...dim, disabled: !dim.disabled } : dim
              ),
            }
          : metric
      )
    );
  };

  useEffect(fetchMetricsTopics, []);

  const component = (
    <div className="w-full max-w-4xl mx-auto p-4">
      <h2 className="text-2xl font-bold mb-4">Metrics Configuration</h2>

      {/* Namespace level accordion */}
      <Accordion type="multiple" className="w-full">
        {Object.entries(groupedMetrics).map(([namespace, namespaceMetrics]) => (
          <AccordionItem key={namespace} value={`namespace-${namespace}`}>
            <AccordionTrigger className="text-lg font-semibold cursor-pointer">
              <div className="flex items-center gap-2">
                {namespace}
                <Badge variant="outline" className="text-xs">
                  {namespaceMetrics.length} metrics
                </Badge>
              </div>
            </AccordionTrigger>
            <AccordionContent>
              {/* Metrics level accordion */}
              <Accordion type="multiple" className="w-full pl-4">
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
                          {metric.disabled && (
                            <Badge variant="secondary" className="ml-2 text-xs">
                              Disabled
                            </Badge>
                          )}
                        </span>
                      </div>
                    </AccordionTrigger>
                    <div className="absolute right-8 top-4 transform flex items-center gap-2 z-10">
                      <span className="text-sm text-muted-foreground">Enable</span>
                      <Switch
                        checked={!metric.disabled}
                        onCheckedChange={() => toggleMetricDisabled(metric.namespace, metric.topic)}
                      />
                    </div>
                    <AccordionContent>
                      <div className="pl-4 space-y-2">
                        {metric.dimensions.map((dimension) => (
                          <div
                            key={dimension.id}
                            className={`flex items-center justify-between p-2 rounded border ${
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
                              <span className="text-xs text-muted-foreground">Enable</span>
                              <Switch
                                checked={!dimension.disabled}
                                onCheckedChange={() =>
                                  toggleDimensionDisabled(metric.namespace, metric.topic, dimension.id)
                                }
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

  function filterMetrics(): MetricTopic[] {
    const filteredMetrics = metricTopicList
      .map((metric) => {
        const topicMatches =
          metric.namespace.toLowerCase().includes(query.toLowerCase()) ||
          metric.topic.toLowerCase().includes(query.toLowerCase());

        const filteredDimensions = metric.dimensions.filter((s) =>
          s.dimensions.toLowerCase().includes(query.toLowerCase())
        );

        if (topicMatches || filteredDimensions.length > 0) {
          return { ...metric, dimensions: filteredDimensions };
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
