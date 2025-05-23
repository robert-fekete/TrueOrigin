import MetricTopic from "@/models/metrics/MetricTopic";
import ApiResponse from "../ApiResponse";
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

    // public async AddMilestone(input: MilestoneInput): Promise<Response> {

    //     var utcTimestamp = Date.UTC(input.timestamp.getUTCFullYear(), input.timestamp.getUTCMonth(),
    //         input.timestamp.getUTCDate(), input.timestamp.getUTCHours(),
    //         input.timestamp.getUTCMinutes(), input.timestamp.getUTCSeconds());

    //     const data = {
    //         label: input.label,
    //         metricName: input.metricName,
    //         isGlobal: input.isGlobal,
    //         ticks: this.ToCSharpTicks(utcTimestamp.valueOf())
    //     }

    //     return await this.PostData(this.url, data);
    // }

}

export default MetricsClient;