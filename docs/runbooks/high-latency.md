# High API latency

Owner: platform

1. Check the p95 latency metric in Prometheus.
2. Inspect API logs and correlate requests using trace_id.
3. Check PostgreSQL query latency and RabbitMQ availability.
4. Roll back or disable the suspected change if latency remains above the SLO.
5. Verify p95 latency returns below 500ms.
