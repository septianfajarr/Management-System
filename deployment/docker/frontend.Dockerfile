# syntax=docker/dockerfile:1.7
# Frontend Blazor WASM + Tailwind, lalu static di image Nginx.
# Build context = repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src ./src

# Node 20+ untuk Tailwind CLI build
RUN apt-get update && apt-get install -y --no-install-recommends nodejs npm ca-certificates \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src/src/frontend/ProjectPlanner.Client
RUN npm ci && npm run css:build

WORKDIR /src
RUN dotnet publish src/frontend/ProjectPlanner.Client/ProjectPlanner.Client.csproj \
    --configuration Release --output /app/publish

# ---- Static ----
FROM nginx:1.27-alpine AS runtime
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
EXPOSE 80
