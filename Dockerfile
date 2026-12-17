# Build stage: .NET 10 SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Shared build settings and central package versions must be present for restore
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY VoxSpend.Core/*.csproj ./VoxSpend.Core/
COPY VoxSpend.Data/*.csproj ./VoxSpend.Data/
COPY VoxSpend.WebApi/*.csproj ./VoxSpend.WebApi/

# Restore only the API and its dependencies (the solution also contains the test project)
RUN dotnet restore VoxSpend.WebApi/VoxSpend.WebApi.csproj

# Copy the rest of the application code
COPY . .

RUN dotnet publish VoxSpend.WebApi/VoxSpend.WebApi.csproj -c Release -o out --no-restore

# Runtime stage: ASP.NET Core 10 runtime only. No SDK: migrations run through
# DatabaseSettings:AutoMigrate or `dotnet ef database update` from a dev machine / CI.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# ffmpeg is required for audio transcoding; curl is used by the container healthcheck
RUN apt-get update && apt-get install -y --no-install-recommends ffmpeg curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/out .

# The app writes NLog files to logs/ and downloads Vosk models to VoskModels/; everything else stays read-only
RUN mkdir -p VoskModels logs && chown -R $APP_UID:$APP_UID VoskModels logs

# Run as the image's built-in non-root user (APP_UID is defined by the .NET base images)
USER $APP_UID

EXPOSE 8080

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "VoxSpend.WebApi.dll"]
