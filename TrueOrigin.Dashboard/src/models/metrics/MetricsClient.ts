import MetricTopic from "@/models/metrics/MetricTopic";
import ApiResponse from "../ApiResponse";
import MetricData from "@/models/metrics/MetricData";
import MetricQuery from "./MetricQuery";

class MetricsClient {

    apiUrl: string = `${import.meta.env.VITE_API_URL}/metrics`;

    public async FetchAllTopics(signal: AbortSignal): Promise<MetricTopic[]> {

        return await this.FetchData<MetricTopic[]>(this.apiUrl, signal);
    }

    public async FetchMetrics(query: MetricQuery, signal: AbortSignal): Promise<MetricData[]> {
        return await this.FetchDataWithQuery<MetricData[]>(`${this.apiUrl}/data`, { ...query }, signal);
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

    private async FetchData<T>(url: string, signal: AbortSignal): Promise<T> {

        console.log(url);
        const controller = new AbortController();
        const res = await fetch(url, {
            signal: signal,
        });
        const json = (await res.json()) as ApiResponse<T>;
        if (json.success) {
            console.log(json.data);
            return json.data;
        } else {
            console.error(json.error);
            throw new Error(json.error.message);
        }
    }

    private async FetchDataWithQuery<T>(baseUrl: string, params: Record<string, any>, signal: AbortSignal): Promise<T> {

        const url = new URL(baseUrl);

        Object.entries(params).forEach(([key, value]) => {
            url.searchParams.append(key, value.toString());
        })

        console.log(url);
        const controller = new AbortController();
        const res = await fetch(url.toString(), {
            signal: signal,
        });
        const json = (await res.json()) as ApiResponse<T>;
        if (json.success) {
            console.log(json.data);
            return json.data;
        } else {
            console.error(json.error);
            throw new Error(json.error.message);
        }
    }

    // private async PostData(url: string, data: any): Promise<Response> {
    //     console.log(data);
    //     return await fetch(url, { method: "POST", headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data) });
    // }

    // private ToCSharpTicks(ticks: number): number {
    //     return (ticks * 10000) + 621355968000000000
    // }
    private CompareMetricsTopics(a: MetricTopic, b: MetricTopic): number {

        const namespaceCompare = a.namespace.localeCompare(b.namespace);
        if (namespaceCompare !== 0) {
            return namespaceCompare;
        }

        const topicCompare = a.topic.localeCompare(b.topic);
        if (topicCompare !== 0) {
            return topicCompare;
        }

        return 0;
    }
}

export default MetricsClient;