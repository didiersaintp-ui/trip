# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copier les fichiers csproj et restaurer les dépendances
COPY ["GeocodingService.API/GeocodingService.API.csproj", "GeocodingService.API/"]
COPY ["GeocodingService.Application/GeocodingService.Application.csproj", "GeocodingService.Application/"]
COPY ["GeocodingService.Domain/GeocodingService.Domain.csproj", "GeocodingService.Domain/"]
COPY ["GeocodingService.Infrastructure/GeocodingService.Infrastructure.csproj", "GeocodingService.Infrastructure/"]

RUN dotnet restore "GeocodingService.API/GeocodingService.API.csproj"

# Copier tout le code source
COPY . .

# Build du projet
WORKDIR "/src/GeocodingService.API"
RUN dotnet build "GeocodingService.API.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "GeocodingService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Installer les dépendances PostGIS (si nécessaire pour NetTopologySuite)
RUN apt-get update && apt-get install -y \
    libgeos-dev \
    && rm -rf /var/lib/apt/lists/*

EXPOSE 80
EXPOSE 443

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "GeocodingService.API.dll"]
