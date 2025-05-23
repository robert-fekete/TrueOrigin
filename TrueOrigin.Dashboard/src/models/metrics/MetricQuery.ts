
interface MetricQuery {
    from: Date,
    to: Date,
    metricDefinitionId: number,
    dimensionsId: number | undefined,
    resolution: string,
    pagingToken: string | undefined
}

export default MetricQuery;