import DashboardConfig from "@/views/dashboard/DashboardConfig";

export type DashboardConfigList = Record<string, DashboardConfig>;
export const dashboardConfig = {
  // "agent-performance": {
  //   label: "Agent Performance",
  //   metrics: [
  //     {
  //       from: new Date(),
  //       to: new Date(),
  //       resolution: "1h",
  //       aggregation: "avg",
  //       metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
  //     },
  //   ],
  //   variants: ["agent-a", "agent-b"],
  //   variantOverrides: {
  //     "agent-a": {
  //       metrics: [
  //         {
  //           from: new Date(),
  //           to: new Date(),
  //           resolution: "1h",
  //           aggregation: "avg",
  //           metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
  //         }
  //       ]
  //     }
  //   }
  // }
  "true-origin-client": {
    label: "True Origin Client",
    metrics: [
      {
        selection: {
          id: 2,
          dimensionIds: [6, 7, 8]
        },
        description: {
          title: "Object Pool",
          description: "Main metrics related to the client object pool"
        },
        aggregation: "sum"
      },
      {
        selection: {
          id: 2,
          dimensionIds: [5, 9]
        },
        description: {
          title: "Publishing Queue",
          description: "Main metrics related to queue that stores the metrics in the client"
        },
        aggregation: "sum"
      },
      {
        selection: {
          id: 2,
          dimensionIds: [3]
        },
        description: {
          title: "Orphaned files",
          description: "Shows how many files the server found orphaned on start up"
        },
        aggregation: "sum"
      },
    ],
  }
} as DashboardConfigList;
