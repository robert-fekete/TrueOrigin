
interface MetricQuery {
    from: string,
    to: string,
    metricDefinitionId: number,
    dimensionIds: number[],
    resolution: "Size1m" | "Size5m" | "Size1h" | "Size12h" | "Size1d"
}

export default MetricQuery;