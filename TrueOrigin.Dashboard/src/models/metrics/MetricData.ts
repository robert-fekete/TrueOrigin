
interface MetricData {
    namespace: string;
    topic: string;
    instance: string;
    type: string;
    metricDefinitionId: number,
    min: number;
    max: number;
    sum: number;
    average: number;
    count: number;
    timestamp: Date;
}

export default MetricData;