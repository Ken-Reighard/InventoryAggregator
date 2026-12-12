# Stage 1: Use the full .NET 10 SDK image to compile and publish the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the .csproj files first and restore NuGet packages (cached unless project files change)
COPY InventoryAggregator.Core/InventoryAggregator.Core.csproj InventoryAggregator.Core/
COPY InventoryAggregator.Api/InventoryAggregator.Api.csproj InventoryAggregator.Api/
RUN dotnet restore InventoryAggregator.Api/InventoryAggregator.Api.csproj

# Copy the remaining source code and publish a Release build into /app/publish
COPY InventoryAggregator.Core/ InventoryAggregator.Core/
COPY InventoryAggregator.Api/ InventoryAggregator.Api/
RUN dotnet publish InventoryAggregator.Api/InventoryAggregator.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: Start a clean, lightweight runtime image (no SDK or source code included)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Healthcheck
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

# Copy only the compiled output from Stage 1 into /app
COPY --from=build /app/publish .

# Document that ASP.NET Core listens on HTTP port 8080 inside the container
EXPOSE 8080

# Start the web API when the container launches
ENTRYPOINT ["dotnet", "InventoryAggregator.Api.dll"]
