
interface MetricQuery {
    from: string,
    to: string,
    metricDefinitionId: number,
    dimensionIds: number[],
    resolution: "Size1m" | "Size1h" | "Size1d"
}

export default MetricQuery;