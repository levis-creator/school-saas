# syntax=docker/dockerfile:1.7

# Soma backend image. Multi-stage so the runtime image (~210MB) does not carry
# the .NET SDK (~700MB). The migrations job (see docker-compose.yml `migrations`
# service) reuses the SDK stage and exits — production migrations follow the
# separate runbook in LAUNCH.md §3.

ARG DOTNET_VERSION=10.0

# ---------- restore: layer-cached on .csproj alone ----------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS restore
WORKDIR /src

COPY Soma.sln Directory.Build.props global.json ./

# Copy every .csproj first so `dotnet restore` is cached when no project files
# change. Each module is its own line so changing one csproj only busts that
# project's layer.
COPY src/Soma.Common/Soma.Common.csproj                       src/Soma.Common/
COPY src/Soma.Infrastructure/Soma.Infrastructure.csproj       src/Soma.Infrastructure/
COPY src/Soma.Modules.Academics/Soma.Modules.Academics.csproj src/Soma.Modules.Academics/
COPY src/Soma.Modules.Analytics/Soma.Modules.Analytics.csproj src/Soma.Modules.Analytics/
COPY src/Soma.Modules.Attendance/Soma.Modules.Attendance.csproj src/Soma.Modules.Attendance/
COPY src/Soma.Modules.Audit/Soma.Modules.Audit.csproj         src/Soma.Modules.Audit/
COPY src/Soma.Modules.Billing/Soma.Modules.Billing.csproj     src/Soma.Modules.Billing/
COPY src/Soma.Modules.Communications/Soma.Modules.Communications.csproj src/Soma.Modules.Communications/
COPY src/Soma.Modules.Fees/Soma.Modules.Fees.csproj           src/Soma.Modules.Fees/
COPY src/Soma.Modules.Identity/Soma.Modules.Identity.csproj   src/Soma.Modules.Identity/
COPY src/Soma.Modules.Platform/Soma.Modules.Platform.csproj   src/Soma.Modules.Platform/
COPY src/Soma.Modules.Students/Soma.Modules.Students.csproj   src/Soma.Modules.Students/
COPY src/Soma.Modules.Timetable/Soma.Modules.Timetable.csproj src/Soma.Modules.Timetable/
COPY src/Soma.Api/Soma.Api.csproj                             src/Soma.Api/

RUN dotnet restore src/Soma.Api/Soma.Api.csproj

# ---------- build + publish ----------
FROM restore AS publish
COPY src/ src/
RUN dotnet publish src/Soma.Api/Soma.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- migrations: SDK + ef tool, mounts the source at runtime ----------
# Pulled by the `migrations` compose service for `dotnet ef database update`.
# Source is provided via bind-mount, so this stage just installs the tool.
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS migrations
ENV PATH="/root/.dotnet/tools:${PATH}"
RUN dotnet tool install --global dotnet-ef --version 10.0.*
WORKDIR /src
ENTRYPOINT ["dotnet", "ef", "database", "update", \
            "--project", "src/Soma.Infrastructure", \
            "--startup-project", "src/Soma.Api", \
            "--context", "SomaDbContext"]

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime
WORKDIR /app

# curl powers the HEALTHCHECK below; the aspnet image is Debian-slim and ships
# without it. ~3 MB extra, worth the readiness signal compose can act on.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish ./

ENV ASPNETCORE_URLS=http://+:5000 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 5000

HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 \
    CMD curl -fsS http://localhost:5000/health/ready || exit 1

ENTRYPOINT ["dotnet", "Soma.Api.dll"]
