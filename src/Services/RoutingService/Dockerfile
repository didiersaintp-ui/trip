# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files
COPY ["RoutingService.API/RoutingService.API.csproj", "RoutingService.API/"]
COPY ["RoutingService.Application/RoutingService.Application.csproj", "RoutingService.Application/"]
COPY ["RoutingService.Infrastructure/RoutingService.Infrastructure.csproj", "RoutingService.Infrastructure/"]
COPY ["RoutingService.Domain/RoutingService.Domain.csproj", "RoutingService.Domain/"]

# Restore dependencies
RUN dotnet restore "RoutingService.API/RoutingService.API.csproj"

# Copy all source files
COPY . .

# Build the application
WORKDIR "/src/RoutingService.API"
RUN dotnet build "RoutingService.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "RoutingService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Create a non-root user
RUN addgroup --system --gid 1000 appuser \
    && adduser --system --uid 1000 --ingroup appuser --shell /bin/sh appuser

# Copy published files
COPY --from=publish /app/publish .

# Set ownership
RUN chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl --fail http://localhost:8080/health || exit 1

# Run the application
ENTRYPOINT ["dotnet", "RoutingService.API.dll"]
