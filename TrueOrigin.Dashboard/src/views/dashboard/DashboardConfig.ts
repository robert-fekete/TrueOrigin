import { Aggregation } from "@/models/metrics/Aggregation";
import MetricSelection from "../metrics/MetricSelection";

export default interface DashboardConfig {
    label: string,
    metrics: {
        aggregation: Aggregation,
        selection:MetricSelection
    }[],
}