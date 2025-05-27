
interface MetricData {
    namespace: string;
    topic: string;
    dimensions: string;
    dimensionsId: number,
    min: number;
    max: number;
    sum: number;
    average: number;
    count: number;
    timestamp: Date;
}

export default MetricData;