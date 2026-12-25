# CampusBoard API unavailable

Owner: platform

1. Check API pods, readiness and liveness probes.
2. Inspect pod events and API logs.
3. Check PostgreSQL and RabbitMQ dependencies.
4. Restore a healthy API replica or roll back the deployment.
5. Verify the /health endpoint and Prometheus target return to UP.
