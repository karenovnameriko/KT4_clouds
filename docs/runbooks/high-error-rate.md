# High API error rate

Owner: platform

1. Check Prometheus targets and CampusBoard API pod status.
2. Inspect API logs for errors using the request trace ID.
3. Check PostgreSQL and RabbitMQ availability.
4. If the error rate persists, stop risky changes and restore the last healthy deployment.
5. Verify API health and successful document creation.
