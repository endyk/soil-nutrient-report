# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the layer is cached until a project file changes.
COPY SoilReport.slnx ./
COPY src/SoilReport.Domain/SoilReport.Domain.csproj src/SoilReport.Domain/
COPY src/SoilReport.Application/SoilReport.Application.csproj src/SoilReport.Application/
COPY src/SoilReport.Api/SoilReport.Api.csproj src/SoilReport.Api/
RUN dotnet restore src/SoilReport.Api/SoilReport.Api.csproj

COPY src/ src/
RUN dotnet publish src/SoilReport.Api/SoilReport.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# The base image ships a non-root "app" user; APP_UID is its numeric id.
USER $APP_UID
ENTRYPOINT ["dotnet", "SoilReport.Api.dll"]
