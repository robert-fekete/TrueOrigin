
interface MetricData {
    namespace: string;
    topic: string;
    instance: string;
    type: string;
    min: number;
    max: number;
    sum: number;
    average: number;
    count: number;
    timestamp: Date;
}

export default MetricData;