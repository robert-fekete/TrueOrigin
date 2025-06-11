import DashboardConfig from "@/views/dashboard/DashboardConfig";

const configType: string = import.meta.env.VITE_DASHBOARD_CONFIG;
export type DashboardConfigList = Record<string, DashboardConfig>;
const prodDashboardConfig = {
  "true-origin-health": {
    label: "True Origin Health",
    defaultDatePreset: "last_1_week",
    metrics: [
      {
        aggregation: "count",
        selection: {
          id: 2,
          dimensionIds: [
            17,
            35,
            28,
            2,
            33,
            3
          ],
          hiddenDimensions: ["namespace"]
        },
        description: {
          title: "File Read counts (True Origin)",
          description: "Amount of times a reader was created for this metric"
        }
      },
      {
        aggregation: "count",
        selection: {
          id: 2,
          dimensionIds: [
            13
          ],
          hiddenDimensions: ["namespace"]
        },
        description: {
          title: "File Read counts (JobScraper)",
          description: "Amount of times a reader was created for this metric"
        }
      },
      {
        aggregation: "average",
        selection: {
          id: 1,
          dimensionIds: [
            1
          ]
        },
        description: {
          title: "Ingestion Folder Processing",
          description: "Metrics about the ingestion folder processing"
        }
      },
      {
        aggregation: "average",
        selection: {
          id: 14,
          dimensionIds: [
            40
          ]
        },
        description: {
          title: "Ingestion Folder Processing (ms)",
          description: "Amount of time it took to process the ingestion folders"
        }
      },
    ],
  },
  "iphone": {
    label: "iPhone",
    defaultDatePreset: "last_3_days",
    metrics: [
      {
        aggregation: "average",
        selection: {
          id: 6,
          dimensionIds: [
            10,
            11,
            12
          ]
        },
        description: {
          title: "iPhone Prices",
          description: "Shows the iPhone 16 prices over time"
        }
      },
      {
        aggregation: "average",
        selection: {
          id: 4,
          dimensionIds: [
            25,
            23,
            24,
            22
          ],
          hiddenDimensions: ["app"]
        },
        description: {
          title: "True Origin Object Pool",
          description: "Main metrics related to the client object pool"
        }
      },
      {
        aggregation: "average",
        selection: {
          id: 9,
          dimensionIds: [
            21
          ]
        },
        description: {
          title: "True Origin Queue Size",
          description: "Queue Size in the True Origin client"
        }
      },
      {
        aggregation: "sum",
        selection: {
          id: 13,
          dimensionIds: [
            34
          ]
        },
        description: {
          title: "True Origin Metrics Processing Rate",
          description: "The rate of the True Origin client emitting the metrics"
        }
      },
      {
        aggregation: "average",
        selection: {
          id: 12,
          dimensionIds: [
            31
          ]
        },
        description: {
          title: "Orphaned files",
          description: "The number of files the True Origin client finds .inprogress during start up"
        }
      }
      
    ]
  }
} as DashboardConfigList;
const devDashboardConfig = {
  "true-origin-client": {
    label: "True Origin Client",
    defaultDatePreset: "last_1_week",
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
} as DashboardConfigList;

export const dashboardConfig = configType == "Dev" ? devDashboardConfig : prodDashboardConfig;