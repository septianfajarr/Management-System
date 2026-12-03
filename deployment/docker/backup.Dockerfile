# syntax=docker/dockerfile:1.7
# Backup one-shot (profile `tools`). pg_dump -Fc. Role backup.
FROM postgres:18-alpine
ENTRYPOINT ["sh"]
