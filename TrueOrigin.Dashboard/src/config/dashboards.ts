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
        aggregation: "sum"
      },
      // {
      //   selection: {
      //     id: 2,
      //     dimensionIds: [5, 9]
      //   },
      //   aggregation: "sum"
      // },
      // {
      //   selection: {
      //     id: 2,
      //     dimensionIds: [3]
      //   },
      //   aggregation: "sum"
      // },
    ],
  }
} as DashboardConfigList;
