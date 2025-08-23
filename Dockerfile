# Use the official .NET 8 SDK image to build the app
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy solution file and project files
COPY *.sln ./
COPY VoxSpend.Core/*.csproj ./VoxSpend.Core/
COPY VoxSpend.Data/*.csproj ./VoxSpend.Data/
COPY VoxSpend.WebApi/*.csproj ./VoxSpend.WebApi/

# Restore dependencies
RUN dotnet restore

# Copy the rest of the application code
COPY . .

# Build the application
RUN dotnet publish VoxSpend.WebApi/VoxSpend.WebApi.csproj -c Release -o out

# Use the official .NET 8 runtime image for the final stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# Copy the published app from the build stage
COPY --from=build /app/out .

# Create directory for Vosk models
RUN mkdir -p VoskModels

# Expose port 8080 (Azure Container Instances default)
EXPOSE 8080

# Set environment variables for production
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

# Run the application
ENTRYPOINT ["dotnet", "VoxSpend.WebApi.dll"]