import MetricDefinition from "./MetricDefinition";

interface MetricTopic {
    id: number;
    namespace: string;
    topic: string;
    definitions: MetricDefinition[];
}

export default MetricTopic;