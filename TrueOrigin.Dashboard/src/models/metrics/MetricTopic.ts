import MetricDefinition from "./MetricDefinition";

interface MericTopic {
    id: number;
    namespace: string;
    topic: string;
    definitions: MetricDefinition[];
}

export default MericTopic;