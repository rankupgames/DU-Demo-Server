# Ducks Unlimited Kiosk Server

Portfolio snapshot of the backend service for a kiosk and remote display management system. The server coordinates CMS clients, display nodes, templates, content metadata, and media transfer workflows through SignalR.

## Portfolio Context

This repository is preserved as a historical portfolio sample rather than an active production deployment. Local build output, IDE settings, ignored AI scratch folders, and generated artifacts are excluded so the repository presents the source code and architecture cleanly.

## What It Shows

- ASP.NET Core SignalR hub for real-time CMS and display-node communication.
- Client node registration, status tracking, and template assignment.
- Content and media metadata persistence through Entity Framework Core.
- Stream-based media upload/download helpers for large kiosk assets.
- Docker deployment configuration for a hosted demo service.

## Tech Stack

- .NET 8 and ASP.NET Core.
- SignalR for real-time communication.
- Entity Framework Core with SQLite.
- Newtonsoft.Json for payload serialization.
- FFMpegCore for media processing hooks.
- Docker deployment support.

## Repository Layout

```text
Core/                   Shared configuration helpers
Database/               EF Core context, controllers, and models
Hubs/                   SignalR hub implementation
Services/               Scheduled task helpers
System/Storage/         Media and content storage utilities
Startup.cs              Web app services and HTTP pipeline
Program.cs              Host startup
Dockerfile              Production container configuration
Dockerfile-Local        Local test container configuration
```

## Running Locally

```bash
dotnet restore
dotnet run
```

For a local container build:

```bash
docker build -t du-server-test -f Dockerfile-Local .
```

The app reads storage paths and hosting settings from environment variables in deployed environments. The checked-in `config.json` is demo configuration only.

## Related Repositories

- `DU-Demo-CMS-Panel`: web CMS/admin interface.
- `Remote-Display-Nodes`: WPF kiosk/display client.
- `Jahia-CMS-Panel`: original Jahia CMS module integration.
