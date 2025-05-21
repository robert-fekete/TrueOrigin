export const dashboardConfig = {
  "agent-performance": {
    label: "Agent Performance",
    metrics: [
      {
        from: new Date(),
        to: new Date(),
        resolution: "1h",
        aggregation: "avg",
        metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
      },
      {
        from: new Date(),
        to: new Date(),
        resolution: "1h",
        aggregation: "avg",
        metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
      },
      {
        from: new Date(),
        to: new Date(),
        resolution: "1h",
        aggregation: "avg",
        metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
      },
      {
        from: new Date(),
        to: new Date(),
        resolution: "1h",
        aggregation: "avg",
        metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
      },
      {
        from: new Date(),
        to: new Date(),
        resolution: "1h",
        aggregation: "avg",
        metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
      },
      // ...more metrics
    ],
    variants: ["agent-a", "agent-b"],
    variantOverrides: {
      "agent-a": {
        metrics: [
          {
            from: new Date(),
            to: new Date(),
            resolution: "1h",
            aggregation: "avg",
            metrics: [{ namespace: "agents", topic: "profit", label: "Agent A" }]
          }
        ]
      }
    }
  }
};
