# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["src/BuildingBlocks/Common/Common.csproj", "src/BuildingBlocks/Common/"]
COPY ["src/Services/DataIngestor/DataIngestor.Domain/DataIngestor.Domain.csproj", "src/Services/DataIngestor/DataIngestor.Domain/"]
COPY ["src/Services/DataIngestor/DataIngestor.Application/DataIngestor.Application.csproj", "src/Services/DataIngestor/DataIngestor.Application/"]
COPY ["src/Services/DataIngestor/DataIngestor.Infrastructure/DataIngestor.Infrastructure.csproj", "src/Services/DataIngestor/DataIngestor.Infrastructure/"]
COPY ["src/Services/DataIngestor/DataIngestor.API/DataIngestor.API.csproj", "src/Services/DataIngestor/DataIngestor.API/"]

# Restore dependencies
RUN dotnet restore "src/Services/DataIngestor/DataIngestor.API/DataIngestor.API.csproj"

# Copy all source files
COPY . .

# Build the application
WORKDIR "/src/src/Services/DataIngestor/DataIngestor.API"
RUN dotnet build "DataIngestor.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "DataIngestor.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Create non-root user
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser:appuser /app
USER appuser

# Copy published files
COPY --from=publish /app/publish .

# Expose ports
EXPOSE 8080
EXPOSE 8081

# Environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
  CMD curl -f http://localhost:8080/health/live || exit 1

# Entry point
ENTRYPOINT ["dotnet", "DataIngestor.API.dll"]
