import MetricTopic from "@/models/metrics/MetricTopic";
import MetricData from "@/models/metrics/MetricData";
import MetricQuery from "./MetricQuery";
import RestClient from "../RestClient";
import MetricDataCache from "../MetricDataCache";

class MetricsClient {

    client: RestClient = new RestClient();
    cache: MetricDataCache = new MetricDataCache(async (q, s) => await this.client.fetchPagedData<MetricData>(`${this.apiUrl}/data`, { ...q }, s));
    apiUrl: string = `${import.meta.env.VITE_API_URL}/metrics`;

    public async fetchEnabledTopics(signal: AbortSignal): Promise<MetricTopic[]> {

        return await this.client.fetchData<MetricTopic[]>(this.apiUrl, signal);
    }

    public async fetchAllTopics(signal: AbortSignal): Promise<MetricTopic[]> {

        return await this.client.fetchData<MetricTopic[]>(`${this.apiUrl}/all`, signal);
    }

    public async fetchMetrics(query: MetricQuery, signal: AbortSignal): Promise<MetricData[]> {
        return await this.cache.get(query, signal);
    }

    public async toggleTopicDisabled(topicId: Number, signal: AbortSignal): Promise<void> {
        await this.client.postData(`${this.apiUrl}/disableTopic`, { id: topicId }, signal);
    }

    public async toggleDimensionsDisabled(dimensionId: Number, signal: AbortSignal): Promise<void> {
        await this.client.postData(`${this.apiUrl}/disableDimension`, { id: dimensionId }, signal);
    }

    public clearCache() {
        this.cache.clear();
    }
}

export default MetricsClient;