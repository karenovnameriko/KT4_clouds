# CampusBoard SLO

Owner: platform

## Critical user journeys

1. Create a document: POST /api/documents.
2. Retrieve a document: GET /api/documents/{id}.

## Service level indicators

- Availability: successful 2xx/3xx document API requests divided by valid document API requests.
- Latency: p95 of document API request duration.
- Excluded endpoints: /health and /metrics.
- Client validation errors (4xx) are excluded from availability failures.

## Objectives

- Availability: 99% over a rolling 30-day window.
- Latency: p95 below 500 ms.
- Error budget: 1% of valid requests.

## Policy

A critical alert requires investigation by the platform owner. During error-budget exhaustion, risky releases are paused until reliability is restored.
