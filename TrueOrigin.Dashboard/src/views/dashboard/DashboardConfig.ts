import { Aggregation } from "@/models/metrics/Aggregation";
import MetricSelection from "../metrics/MetricSelection";
import MetricDescription from "../metrics/MetricDescription";

export default interface DashboardConfig {
    label: string,
    defaultDatePreset: string,
    metrics: {
        aggregation: Aggregation,
        selection: MetricSelection,
        description?: MetricDescription
    }[],
}