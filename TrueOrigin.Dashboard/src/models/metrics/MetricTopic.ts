import MetricDimensions from "./MetricDimensions";

interface MetricTopic {
    id: number;
    namespace: string;
    topic: string;
    dimensions: MetricDimensions[];
    disabled: boolean;
}

export default MetricTopic;