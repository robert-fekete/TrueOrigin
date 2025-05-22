import MetricsClass from "@/views/browser/MericsClass";
import ApiResponse from "./ApiResponse";

class MetricsClient {

    apiUrl: string = `${import.meta.env.VITE_API_URL}/metrics`;

    public async FetchAllTopics(signal: AbortSignal): Promise<MetricsClass[]> {

        return await this.FetchData(this.apiUrl, signal)
            .then(res => res.sort(this.CompareMetricsTopics));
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

    private async FetchData(url: string, signal: AbortSignal): Promise<MetricsClass[]> {

        console.log(url);
        const controller = new AbortController();
        const res = await fetch("https://localhost:7177/api/metrics", {
            signal: signal,
        });
        const json = (await res.json()) as ApiResponse<MetricsClass[]>;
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
    private CompareMetricsTopics(a: MetricsClass, b: MetricsClass): number {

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