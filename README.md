# Ducks Unlimited Kiosk Server

Backend service for the Ducks Unlimited kiosk and remote display demo system. The server coordinates operator CMS clients, display nodes, templates, content metadata, media storage, and real-time updates through SignalR.

Portfolio home and related work: [migueldevs.com](https://migueldevs.com).

## Portfolio Context

This repository is a public-facing portfolio/source snapshot rather than a hardened production deployment. Local build output, IDE settings, runtime data, and generated artifacts are ignored so the repository presents the architecture clearly. The checked-in `config.json` is demo configuration.

Before publishing publicly, confirm permission to show any client naming, Ducks Unlimited references, screenshots, and sample content associated with the broader project.

## Role In The System

`DU-Demo-Server` is the source of coordination for the whole kiosk system.

```text
DU-Demo-CMS-Panel or Jahia-CMS-Panel
  -> SignalR master-client commands
  -> DU-Demo-Server /serverhub
  -> display-node commands/content/media
  -> Remote-Display-Nodes
```

Admin frontends register as master clients. Display nodes register as client nodes. The server tracks connected nodes, stores content/template metadata in SQLite, streams media payloads in chunks, and broadcasts state changes back to the admin frontend and display clients.

## Hub Contract Overview

The hub is exposed at `/serverhub`. Important message families include:

- Master-client registration and initial state: `RegisterMaster`, `ReceiveConfirmation`, `UpdatedClientNodeList`, `UpdateContentData`, `UpdateTemplateData`.
- Display-node registration and updates: `RegisterClientNode`, `UpdateNodeProfileInClient`, `RequestTemplateFromServer`, `UpdateTemplateInClient`.
- Operator writes: `UpdateClientNodeInDatabase`, `UpdateTemplateInDatabase`, `DeleteObject`.
- Media/content transfer: `UploadToStorageStream`, `UploadMediaToStorageStream`, `DownloadFromStorageStream`, `DownloadMediaFromStorageStream`.
- Node health/status helpers: `PingCheck`, disconnect handling, screenshot updates.

Both `DU-Demo-CMS-Panel` and `Jahia-CMS-Panel` are intended to use this same master-client contract, which is why those two frontends are swappable.

## What It Shows

- ASP.NET Core SignalR hub for real-time CMS and display-node communication.
- Client node registration, status tracking, screenshot references, and template assignment.
- Entity Framework Core persistence for node, content, media, and template metadata.
- Stream-based media upload/download helpers for larger kiosk assets.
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
Core/                   Shared configuration and storage path helpers
Database/               EF Core context, controllers, and models
Hubs/                   SignalR hub implementation
Services/               Scheduled task helpers
System/Storage/         Media and content storage utilities
Startup.cs              Web app services, CORS, WebSockets, endpoints
Program.cs              Host startup and storage initialization
Dockerfile              Production-style container configuration
Dockerfile-Local        Local test container configuration
config.json             Demo server display/origin config
```

## Configuration

The server uses environment variables for storage locations:

- `STORAGE_PATH`: SQLite database/data directory. Defaults to `/var/lib/data`.
- `MEDIA_PATH`: media storage directory. Defaults to `/var/lib/data/media`.
- `CONFIG_PATH`: config directory. Defaults to the app base `config` folder.

For production, move allowed origins, public hostnames, and server mode into explicit environment-specific configuration. The current CORS setup is permissive for demo convenience and should be tightened before deploying.

## Running Locally

```bash
dotnet restore
dotnet run
```

For a local container build:

```bash
docker build -t du-server-test -f Dockerfile-Local .
```

The server listens on port `8080` in the current host configuration and exposes a health page at `/health` plus a browser-friendly root health view.

## Release Notes

- `dotnet build DU-Demo-Server.sln` currently succeeds.
- The build emits nullable-reference warnings. They are not blocking compilation, but they should be cleaned up before treating this as maintained production code.
- The hub currently has no authentication boundary between master clients and display nodes. Do not expose it publicly without auth, origin restrictions, and rate limits.
- Demo hostnames and local defaults are expected in this snapshot.

## What I Would Do Differently

- Introduce a versioned shared contract for SignalR methods and payload models.
- Add auth and roles for admin/master clients versus display nodes.
- Replace the permissive CORS policy with configuration-driven allowed origins.
- Use EF migrations instead of `EnsureCreated()` for managed schema evolution.
- Add integration tests for registration, template assignment, media upload/download, and disconnect behavior.
- Move media streaming toward resumable binary transfer with checksums and explicit size limits.

## Related Repositories

- `DU-Demo-CMS-Panel`: standalone web CMS/admin interface.
- `Remote-Display-Nodes`: WPF kiosk/display client.
- `Jahia-CMS-Panel`: original Jahia CMS module integration and alternate admin frontend.
