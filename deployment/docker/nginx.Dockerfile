# syntax=docker/dockerfile:1.7
# Nginx reverse proxy + static Blazor. Multi-stage. Build context = repo root.

FROM node:20-bookworm-slim AS css
WORKDIR /src/src/frontend/ProjectPlanner.Client
COPY src/frontend/ProjectPlanner.Client/package.json src/frontend/ProjectPlanner.Client/package-lock.json ./
RUN npm ci
COPY src/frontend/ProjectPlanner.Client/Styles ./Styles
RUN npm run css:build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src ./src
COPY --from=css /src/src/frontend/ProjectPlanner.Client/wwwroot/css/app.css /src/src/frontend/ProjectPlanner.Client/wwwroot/css/app.css
WORKDIR /src
RUN dotnet publish src/frontend/ProjectPlanner.Client/ProjectPlanner.Client.csproj \
    --configuration Release --output /app/publish

FROM nginx:1.27-alpine AS runtime
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
COPY deployment/docker/nginx.conf /etc/nginx/nginx.conf
RUN mkdir -p /var/www/acme
EXPOSE 80 443

