# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files and restore dependencies
COPY ["Services/RealtimeService/RealtimeService.API/RealtimeService.API.csproj", "Services/RealtimeService/RealtimeService.API/"]
COPY ["Services/RealtimeService/RealtimeService.Application/RealtimeService.Application.csproj", "Services/RealtimeService/RealtimeService.Application/"]
COPY ["Services/RealtimeService/RealtimeService.Domain/RealtimeService.Domain.csproj", "Services/RealtimeService/RealtimeService.Domain/"]
COPY ["Services/RealtimeService/RealtimeService.Infrastructure/RealtimeService.Infrastructure.csproj", "Services/RealtimeService/RealtimeService.Infrastructure/"]
COPY ["BuildingBlocks/Common/Common.csproj", "BuildingBlocks/Common/"]

RUN dotnet restore "Services/RealtimeService/RealtimeService.API/RealtimeService.API.csproj"

# Copy all source files
COPY . .

# Build the application
WORKDIR "/src/Services/RealtimeService/RealtimeService.API"
RUN dotnet build "RealtimeService.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "RealtimeService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Install ca-certificates for HTTPS calls to external APIs
RUN apt-get update && apt-get install -y ca-certificates && rm -rf /var/lib/apt/lists/*

EXPOSE 8080
EXPOSE 8081

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "RealtimeService.API.dll"]
