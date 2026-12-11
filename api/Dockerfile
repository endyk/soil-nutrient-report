# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the layer is cached until a project file changes.
COPY SoilReport.slnx ./
COPY src/SoilReport.Domain/SoilReport.Domain.csproj src/SoilReport.Domain/
COPY src/SoilReport.Application/SoilReport.Application.csproj src/SoilReport.Application/
COPY src/SoilReport.Infrastructure/SoilReport.Infrastructure.csproj src/SoilReport.Infrastructure/
COPY src/SoilReport.Api/SoilReport.Api.csproj src/SoilReport.Api/
RUN dotnet restore src/SoilReport.Api/SoilReport.Api.csproj

COPY src/ src/
RUN dotnet publish src/SoilReport.Api/SoilReport.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# One-shot migration runner for local development (docker compose). The API never migrates itself, and the
# deploy workflow applies the same migrations through a `dotnet ef migrations bundle`.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS migrator
WORKDIR /src
COPY .config/ .config/
RUN dotnet tool restore
COPY src/ src/
RUN dotnet restore src/SoilReport.Infrastructure/SoilReport.Infrastructure.csproj
CMD ["bash", "-c", "for i in $(seq 1 30); do dotnet ef database update --project src/SoilReport.Infrastructure --startup-project src/SoilReport.Infrastructure --connection \"$ConnectionStrings__SoilReport\" && exit 0; echo \"database not ready, retry $i/30\"; sleep 3; done; exit 1"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
# Microsoft.Data.SqlClient refuses to run in globalization-invariant mode, which the alpine image enables by default.
RUN apk add --no-cache icu-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# The base image ships a non-root "app" user; APP_UID is its numeric id.
USER $APP_UID
ENTRYPOINT ["dotnet", "SoilReport.Api.dll"]
