import { Accordion, AccordionContent, AccordionItem, AccordionTrigger } from "@/components/ui/accordion";
import { useEffect, useState } from "react";
import MetricTopic from "@/models/metrics/MetricTopic";
import MetricsClient from "@/models/metrics/MetricsClient";
import { Input } from "@/components/ui/input";

export default function BrowserView() {
  const metricsClient = new MetricsClient();

  const [query, setQuery] = useState("");
  const [metricTopicList, setMetricsClassList] = useState<MetricTopic[]>([]);
  const filteredList = filterMetrics();

  useEffect(fetchMetricsTopics, []);

  const component = (
    <div className="p-4 max-w-md space-y-4">
      <Input placeholder="Search topics..." value={query} onChange={(e) => setQuery(e.target.value)} />

      <Accordion type="multiple" className="w-full">
        {filteredList.map((metric, idx) => (
          <AccordionItem key={`${metric.namespace}-${metric.topic}`} value={`item-${idx}`}>
            <AccordionTrigger>{`${metric.namespace}\\${metric.topic}`}</AccordionTrigger>
            <AccordionContent>
              <ul className="pl-4 space-y-1 text-left">
                {metric.dimensions.map((def) => (
                  <li key={def.id} className="text-sm text-muted-foreground">
                    {def.dimensions}
                  </li>
                ))}
              </ul>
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
        setMetricsClassList(res);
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
