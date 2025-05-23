import MetricTopic from "@/models/metrics/MetricTopic";
import MetricData from "@/models/metrics/MetricData";
import MetricQuery from "./MetricQuery";
import RestClient from "../RestClient";

class MetricsClient {

    client: RestClient = new RestClient();
    apiUrl: string = `${import.meta.env.VITE_API_URL}/metrics`;

    public async FetchAllTopics(signal: AbortSignal): Promise<MetricTopic[]> {

        return await this.client.FetchData<MetricTopic[]>(this.apiUrl, signal);
    }

    public async FetchMetrics(query: MetricQuery, signal: AbortSignal): Promise<MetricData[]> {
        return await this.client.FetchPagedData<MetricData>(`${this.apiUrl}/data`, { ...query }, signal);
    }
}

export default MetricsClient;