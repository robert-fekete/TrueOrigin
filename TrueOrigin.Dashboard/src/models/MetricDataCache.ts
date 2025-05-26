import MetricData from "./metrics/MetricData";
import MetricQuery from "./metrics/MetricQuery";

export default class MetricDataCache {
  private cache = new Map<string, Promise<MetricData[]>>();

  constructor(private fetcher: (query: MetricQuery, signal: AbortSignal ) => Promise<MetricData[]>) {}

  async get(query: MetricQuery, signal: AbortSignal): Promise<MetricData[]> {
    const cacheKey = this.buildKey(query);
    const queryAll = { ...query, dimensionIds: undefined };

    if (!this.cache.has(cacheKey))
    {
      const promise = this.fetcher(queryAll, signal);
      this.cache.set(cacheKey, promise);
    }

    const result = await this.cache.get(cacheKey)!
    return result.filter(d => query.dimensionIds?.includes(d.metricDefinitionId));
  }

  invalidate(query: MetricQuery) {
    this.cache.delete(this.buildKey(query));
  }

  clear() {
    console.log("Clearing cache");
    this.cache.clear();
  }

  buildKey(query: MetricQuery): string {
    return `${query.metricDefinitionId}|${query.resolution}|${query.from}|${query.to}`;
  }
}
