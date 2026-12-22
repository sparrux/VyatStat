# Plan

Approved: 2026-12-22

Issue: #12. Record only significant decisions: details may change at any time.

Decisions from the planning interview:

- **The VPS has at least 4 GB of memory:** the whole stack with otel-lgtm runs on it, every container has a limit.
- **Grafana is reachable only through an SSH tunnel.**
- **`/health` and `/alive` are not public:** Caddy proxies only `/api/*`.

Out of scope: publishing the image and the VPS itself (#13), backups (#14).

## 1. Image, compose, Caddy and documentation

- **Status:** Done
- **What:** the API image, the production compose file with Caddy, PostgreSQL and otel-lgtm, a local override that builds
  the image from source, `docs/ru/deployment/docker.md`.

### Notes and decisions

- The image is Alpine with ICU and tzdata: small, and its `wget` is enough for the health check.
- Forwarded headers are turned on by configuration, not code: only the deployment is behind a proxy. Without them the
  CSRF token endpoint fails, because the API sees plain HTTP.
- `docker-compose.dev.yml` is for checking the production setup, not for development: that is what Aspire is for.
- otel-lgtm lets anyone in as an admin and keeps logs forever by default, both are changed.

## 2. Tests

- **Status:** Done
- **What:** functional tests of the API behind a proxy; the compose setup is checked by hand.
