# Overview

True Origin is a metric service that can collect various user defined metrics and display them on dashboards.

With True Origin you can abstract away the data gathering and metrics from your services and you can create independent monitors (e.g. disk space) without doing redundant work.

# Schema

Each datapoint has a Namespace, a Topic and zero or more dimensions.

**Namespace**: This is meant to group the data. It can be the name of the application or e.g. "Infrastructure" for independent monitors like disk space

**Topic**: This is what mainly describes the data. e.g. `Log errors`, `Disk space`, etc.

**Dimensions**: If needed, you can differentiate data within a topic using dimensions. In case of log errors a dimension could be the log level (`level: warning`, `level: error`), the type of the log message (`type: audit`) or the class/component the log is comming from (`name: archiver`, `name: user_service`)

# Resolution and Aggregation

The data can be viewed in the following resolutions:

- 1 minute
- 5 minutes
- 1 hour
- 12 hours
- 1 day

The following aggregation strategy are available for the selected resolution:

- Min
- Max
- Count
- Sum
- Average

Examples:

- Minimum value of 5 minutes buckets over the selected time range
- Average value of 1 hour buckets over the selected time range

# Browser

In the Browser view, the user can explore the various namespaces and topics to get an overview of what data is available to create dashboards from.

[![Browser view](screenshots/browser.png)](screenshots/browser.png)

# Editor

In the Editor view, the user can explore the data for the namespace and topic they selected and can configure presets that can be used on the dashboards.

[![Editor view](screenshots/editor.png)](screenshots/editor.png)

# Dashboard

In the Dashboard view, the user can explore one of the dashboards they set up. The aggregation (sum/avg/etc.) is selected for each graph when the dashboard is created, but the time range and resolution can be changed for each dashboard. For both the time range and resolution a default value is configured for the most common use case.

Example:
[![Dashboard 1](screenshots/dashboard1.png)](screenshots/dashboard1.png)
Example:
[![Dashboard 2](screenshots/dashboard2.png)](screenshots/dashboard2.png)
