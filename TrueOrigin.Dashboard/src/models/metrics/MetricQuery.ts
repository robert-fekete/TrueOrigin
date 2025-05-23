
interface MetricQuery {
    from: string,
    to: string,
    metricDefinitionId: number,
    dimensionsId: number[] | undefined,
    resolution: "Size1m" | "Size1h" | "Size1d"
}

export default MetricQuery;