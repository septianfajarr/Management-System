# syntax=docker/dockerfile:1.7
# API multi-stage. Build context = repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src

# Pinned versioning + central package management + dotnet-ef
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY .config ./.config

# Source
COPY src ./src

RUN dotnet restore src/backend/ProjectPlanner.Api/ProjectPlanner.Api.csproj
RUN dotnet publish src/backend/ProjectPlanner.Api/ProjectPlanner.Api.csproj \
    --configuration Release --no-restore --output /app/publish

# ---- Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0.404 AS runtime
WORKDIR /app

# Non-root runtime user (image ships `app`; Ubuntu server admin hanya di host)
COPY --from=build --chown=app:app /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "ProjectPlanner.Api.dll"]
