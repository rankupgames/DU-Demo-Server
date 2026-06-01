# Use the .NET SDK image for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

# Set working directory
WORKDIR /build

# Copy project files first
COPY ["ProjectDUMainConsole.csproj", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["DU-Demo-Server.sln", "./"]

# Display directory contents and restore
RUN ls -la && \
    dotnet restore ProjectDUMainConsole.csproj --verbosity detailed

# Copy everything else
COPY . .

# Build and publish
RUN dotnet publish ProjectDUMainConsole.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    --verbosity detailed

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0

# Create mount points for hosted persistent storage
RUN mkdir -p /var/lib/data /var/lib/data/media

WORKDIR /app

# Copy the published application
COPY --from=build /app/publish .

# Set environment variables
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://+:8080 \
    STORAGE_PATH=/var/lib/data \
    MEDIA_PATH=/var/lib/data/media

# Add FFmpeg installation
RUN apt-get update && apt-get install -y ffmpeg

# Expose application port
EXPOSE 8080

ENTRYPOINT ["dotnet", "ProjectDUMainConsole.dll"]
