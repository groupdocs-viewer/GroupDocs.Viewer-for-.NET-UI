# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

GroupDocs.Viewer.UI is a modular .NET library that provides a document viewer UI (embedded Angular SPA) with pluggable API backends, storage providers, and cache providers. Targets .NET 6.0, .NET 8.0, and .NET 10.0 (ASP.NET Core). Six packages (`Core`, `Api`, `UI`, `SelfHost.Api`, `Api.Local.Storage`, `Api.Local.Cache`) also target .NET Framework 4.6.2 for ASP.NET (System.Web) Web Forms and MVC 5 apps.

## Build Commands

```bash
dotnet build ./GroupDocs.Viewer.UI.sln                    # Build entire solution
dotnet test ./tests/GroupDocs.Viewer.UI.Api.Tests          # Run all tests
dotnet test ./tests/GroupDocs.Viewer.UI.Api.Tests --filter "FullyQualifiedName~ClassName.MethodName"  # Run single test
dotnet test ./tests/GroupDocs.Viewer.UI.NetFramework.Tests # .NET Framework 4.8 tests (Windows only)
```

The net462 target is built when `EnableNetFramework` is true, the default on Windows (`build/dependencies.props`); elsewhere, as in the Docker build on Linux, it's off. `-p:EnableNetFramework=false` turns it off on Windows too.

Production packaging is done via `build.ps1` (PowerShell), which packs all 12 NuGet packages into `./build_out/` and fails if the six packages above lack `lib/net462` or the UI package lacks its `web.config` transforms. CI runs on Windows with .NET 6.0, 8.0, and 10.0.

## Architecture

The solution is layered into three tiers connected via dependency injection:

**Core layer** (`GroupDocs.Viewer.UI.Core`, netstandard2.0 + net462): Defines interfaces (`IFileStorage`, `IFileCache`) and configuration types (`Config`, `RenderingMode`, `ZoomLevel`). No ASP.NET dependency.

**API layer** (`GroupDocs.Viewer.UI.Api`): Request handling in the host-neutral `ViewerApiService`, URL building, error handling. Endpoints: `/list-dir`, `/upload-file`, `/view-data`, `/create-pages`, `/create-pdf`, `/get-page`, `/get-thumb`, `/get-pdf`, `/get-resource`.

**UI layer** (`GroupDocs.Viewer.UI`): Serves the Angular SPA from embedded resources at a configurable path (default `/viewer`), through the host-neutral `UIResourceCatalog`.

### Hosts

`Api`, `UI` and `SelfHost.Api` keep host-specific code in two folders, each compiled for its targets only:

- `AspNetCore/` (net6.0+): `ViewerController`, filters, `endpoints.MapGroupDocsViewerUI/Api`, the `IMvcBuilder` registration
- `SystemWeb/` (net462): `HttpTaskAsyncHandler`s, `RouteTable.Routes.MapGroupDocsViewerUI/Api` (namespace `System.Web.Routing`) with `RequireAuthorization`, the `IServiceCollection` registration

Both hosts must answer the same requests alike: the golden cases in `tests/GroupDocs.Viewer.UI.Api.Tests/Golden/` run against both. `samples/GroupDocs.Viewer.UI.Sample.SystemWeb` is a .NET Framework 4.8 app that `dotnet run` starts in IIS Express on Windows. It's in the solution, and where `EnableNetFramework` is false it builds as an empty library, so the solution builds on Linux too. The net48 test project isn't in the solution.

### API Implementations (pick one)

- `SelfHost.Api` — cross-platform rendering via GroupDocs.Viewer (SkiaSharp + GroupDocs native assets)
- `SelfHost.Api.CrossPlatform` — deprecated as of 26.8.0; identical to `SelfHost.Api` and forwards to it
- `Cloud.Api` — Delegates to GroupDocs Cloud API

`SelfHost.Api` builds its engine-facing code from `SelfHost.Api.Shared` (MSBuild shared project).

### Storage Providers (pick one)

`Api.Local.Storage` | `Api.Cloud.Storage` | `Api.AzureBlob.Storage` | `Api.AwsS3.Storage`

### Cache Providers (pick one)

`Api.Local.Cache` | `Api.InMemory.Cache`

### Rendering Modes

- `RenderingMode.Html` (default) — documents as HTML with resources
- `RenderingMode.Image` — documents as PNG/JPG images

## Key Patterns

- **Extension methods** for DI registration live in namespace `Microsoft.Extensions.DependencyInjection` and `Microsoft.AspNetCore.Builder` (`System.Web.Routing` on .NET Framework)
- **Options pattern** via `IOptions<T>` for configuration
- **Fluent builder** for setup: `AddGroupDocsViewerUI(config => { ... })`
- All packages share synchronized version numbers (currently 26.10.0), defined in `build/dependencies.props`
- Package versions for dependencies are centralized in `build/dependencies.props`
- `global.json` pins SDK to 6.0.400 with `rollForward: latestMajor`

## Tests

xUnit with Moq. Tests are in `tests/GroupDocs.Viewer.UI.Api.Tests/` (net6.0/8.0/10.0). `tests/GroupDocs.Viewer.UI.NetFramework.Tests/` (net48) links the host-neutral tests from there and adds the System.Web tests in `SystemWeb/`. CI collects XPlat Code Coverage via Coverlet.
