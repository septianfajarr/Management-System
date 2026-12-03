# syntax=docker/dockerfile:1.7
# Migrator one-shot (profile `tools`). dotnet-ef 10.0.15 pinned via .config/dotnet-tools.json.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS migrator
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY .config ./.config
COPY src ./src

RUN dotnet tool restore
RUN dotnet restore src/backend/ProjectPlanner.Api/ProjectPlanner.Api.csproj

ENTRYPOINT ["sh", "-c", "dotnet ef database update \
  --project src/backend/ProjectPlanner.Infrastructure \
  --startup-project src/backend/ProjectPlanner.Api \
  --connection \"$ConnectionStrings__Default\""]
