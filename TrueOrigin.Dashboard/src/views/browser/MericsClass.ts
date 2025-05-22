import MetricDefinition from "./MetricDefinition";

interface MetricsClass {
    id: number;
    namespace: string;
    topic: string;
    definitions: MetricDefinition[];
}

export default MetricsClass;