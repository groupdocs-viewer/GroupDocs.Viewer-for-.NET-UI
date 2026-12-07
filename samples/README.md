# UI for GroupDocs.Viewer for .NET (Samples)

This directory contains various sample projects demonstrating different ways to implement and use GroupDocs.Viewer.UI. Below is a description of each sample project.

## Quick reference

| Sample | Hosting | Storage | Cache | Rendering | Demonstrates |
|---|---|---|---|---|---|
| [`GroupDocs.Viewer.UI.Sample`](GroupDocs.Viewer.UI.Sample/) | SelfHost.Api | Local | Local | HTML | Default integration; ships a Dockerfile |
| [`GroupDocs.Viewer.UI.Sample.ViewAsPng`](GroupDocs.Viewer.UI.Sample.ViewAsPng/) | SelfHost.Api | Local | Local | PNG | Rendering documents as PNG |
| [`GroupDocs.Viewer.UI.Sample.AzureCustomDomain`](GroupDocs.Viewer.UI.Sample.AzureCustomDomain/) | SelfHost.Api | Local | Local | JPG | Azure App Service with custom domains; relative URLs; Docker Compose + Nginx |
| [`GroupDocs.Viewer.UI.Sample.StaticContentMode`](GroupDocs.Viewer.UI.Sample.StaticContentMode/) | UI only (no API) | — | — | HTML | Pre-generated static content served from `Content/` |
| [`GroupDocs.Viewer.UI.Sample.StaticContentMode.Generator`](GroupDocs.Viewer.UI.Sample.StaticContentMode.Generator/) | Console | Local | — | HTML | Generates the static content used by the sample above |
| [`GroupDocs.Viewer.UI.Sample.CustomBranding`](GroupDocs.Viewer.UI.Sample.CustomBranding/) | SelfHost.Api | Local | Local | HTML | White-labeling: logo, title, and custom stylesheet |
| [`GroupDocs.Viewer.UI.Sample.Authorization`](GroupDocs.Viewer.UI.Sample.Authorization/) | SelfHost.Api | Local | Local | HTML | Requiring signed-in users: cookie sign-in and a role policy on the UI and the API in an MVC app |
| [`GroupDocs.Viewer.UI.Sample.SystemWeb`](GroupDocs.Viewer.UI.Sample.SystemWeb/) | SelfHost.Api on ASP.NET (.NET Framework 4.8) | Local | Local | HTML | The viewer in a WebForms or MVC app: `Global.asax`, `RouteTable.Routes` and `Web.config`; runs in IIS Express |
| [`GroupDocs.Viewer.UI.SelfHost.Api.App.Sample`](GroupDocs.Viewer.UI.SelfHost.Api.App.Sample/) | UI only (talks to remote API) | — | — | HTML | UI ↔ API split — pairs with `SelfHost.Api.Service.Sample` |
| [`GroupDocs.Viewer.UI.SelfHost.Api.Service.Sample`](GroupDocs.Viewer.UI.SelfHost.Api.Service.Sample/) | SelfHost.Api (API only, CORS) | Local | Local | HTML | API split — pairs with `SelfHost.Api.App.Sample` |
| [`GroupDocs.Viewer.UI.Cloud.Api.Sample`](GroupDocs.Viewer.UI.Cloud.Api.Sample/) | Cloud.Api | Local | Local | HTML | GroupDocs Cloud rendering (needs credentials) |
| [`GroupDocs.Viewer.UI.Sample.CustomCacheProvider`](GroupDocs.Viewer.UI.Sample.CustomCacheProvider/) | SelfHost.Api | Local | **Custom `IFileCache`** | HTML | Implementing a custom cache provider |
| [`GroupDocs.Viewer.UI.Sample.CustomFileStorage`](GroupDocs.Viewer.UI.Sample.CustomFileStorage/) | SelfHost.Api | **Custom `IFileStorage`** | Local | HTML | Implementing a custom storage provider (DB/blob-style) |
| [`GroupDocs.Viewer.UI.CacheFactory.Sample`](GroupDocs.Viewer.UI.CacheFactory.Sample/) | Console | Local | Local | HTML | Pre-warming cache before UI access |
| [`GroupDocs.Viewer.UI.Sample.Performance`](GroupDocs.Viewer.UI.Sample.Performance/) | SelfHost.Api | Local | Local | HTML | Faster rendering: first page first, a default font, pages without fonts, sheets split into pages, a lighter PDF, compression and a warm-up |

## Basic Implementation Samples

### GroupDocs.Viewer.UI.Sample

A basic implementation sample showing how to integrate GroupDocs.Viewer UI into an ASP.NET Core application with default settings.

### GroupDocs.Viewer.UI.Sample.ViewAsPng

Demonstrates how to configure the viewer to render documents as PNG images instead of HTML.

### GroupDocs.Viewer.UI.Sample.AzureCustomDomain

Demonstrates how to deploy and run GroupDocs.Viewer.UI on Azure App Service with custom domains. The sample is configured to generate relative URLs by default, ensuring that custom domains work correctly without requiring additional configuration. Includes Docker Compose setup with Nginx to simulate Azure custom domain scenarios locally, and provides step-by-step instructions for deploying to Azure App Service.

### GroupDocs.Viewer.UI.Sample.StaticContentMode

Shows how to implement the viewer in static content mode, where all content is pre-generated and served as static files. The content is pre-generated and located in `Content` folder.

### GroupDocs.Viewer.UI.Sample.StaticContentMode.Generator

A utility application that generates static content for use with the static content mode sample.

### GroupDocs.Viewer.UI.Sample.CustomBranding

Demonstrates how to white-label the viewer with custom colors, logo, and app title. Uses `SetLogoImage()`, `SetLogoText()`, `AddCustomStylesheet()`, and `UITitle` to replace default branding with a custom teal color scheme and "Acme Corp" branding.

### GroupDocs.Viewer.UI.Sample.Authorization

Demonstrates how to require signed-in users in an ASP.NET Core MVC app. Uses cookie authentication with two demo accounts and applies a role-based policy to both the viewer UI and the viewer API with `RequireAuthorization()`. The app also maps the MVC default route, which doesn't reach the viewer API.

### GroupDocs.Viewer.UI.Sample.SystemWeb

Shows the viewer in an ASP.NET app on .NET Framework 4.8, the base of WebForms and MVC apps. `Application_Start` in `Global.asax.cs` registers the viewer's services and maps the UI and the API with `RouteTable.Routes.MapGroupDocsViewerUI()` and `MapGroupDocsViewerApi()`. `Web.config` holds the handler that passes the URLs of the UI's files to ASP.NET, and the binding redirects. The documents and the cache are in `App_Data`, which IIS doesn't serve. Run it with `dotnet run -property:EnableNetFramework=true`, which starts IIS Express.

## API Implementation Samples

### GroupDocs.Viewer.UI.SelfHost.Api.App.Sample

Shows how to separate UI from API into distinct services. Configured to run together with `GroupDocs.Viewer.UI.SelfHost.Api.Service.Sample`.

### GroupDocs.Viewer.UI.SelfHost.Api.Service.Sample

Demonstrates implementing the viewer API as a separate service. Configured to work together with `GroupDocs.Viewer.UI.SelfHost.Api.App.Sample`. 

The main difference here is pre-configured CORS policy that enables UI to call API from web browser.

### GroupDocs.Viewer.UI.Cloud.Api.Sample

Shows how to integrate the viewer with GroupDocs Cloud API. This sample requires credentials that you can obtain for free at https://dashboard.groupdocs.cloud/ (registration required).

## Caching and Storage Samples

### GroupDocs.Viewer.UI.Sample.CustomCacheProvider

Demonstrates how to implement a custom cache provider for the viewer.

### GroupDocs.Viewer.UI.Sample.CustomFileStorage

Demonstrates how to implement a custom `IFileStorage` for a database- or blob-backed store. The sample includes a `DatabaseFileStorage` class that simulates a SQL `VARBINARY(MAX)` column with an in-memory dictionary seeded from disk, and shows how to register the custom storage after `AddGroupDocsViewerSelfHostApi()`. Note that custom storages must implement `ReadFileStreamAsync` (required since 26.3.0).

### GroupDocs.Viewer.UI.CacheFactory.Sample

This example demonstrates how to pre-generate cache before the file is opened using UI. It shows how to implement background processing of documents to improve user experience.

## Performance Samples

### GroupDocs.Viewer.UI.Sample.Performance

Shows settings that make the viewer faster. The first response holds one page, fonts the server doesn't have go to a default font, the HTML pages are sent without fonts, sheets are split into pages of 100 rows, and the PDF for download and printing uses page breaks and lighter spreadsheet output. The app also caches and compresses its responses and warms up the rendering engine when it starts. Every API request logs its time and sends it in the `Server-Timing` header.

## Getting Started

All samples except `GroupDocs.Viewer.UI.Sample.SystemWeb` target .NET 10 and start the same way:

1. Install the .NET 10 SDK.
2. Go to the sample folder, for example `cd samples/GroupDocs.Viewer.UI.Sample`.
3. Run `dotnet run`.
4. Open `https://localhost:5001` or `http://localhost:5000`. Visual Studio opens the browser for you.

Every web sample uses these ports, so only one of them can run at a time. The ports and the other launch settings are in `Properties/launchSettings.json` of each sample.

`GroupDocs.Viewer.UI.Sample.SystemWeb` targets .NET Framework 4.8 and runs on Windows. `dotnet run -property:EnableNetFramework=true` starts it in IIS Express at `http://localhost:5000`.

### Samples that use two apps

- **`GroupDocs.Viewer.UI.SelfHost.Api.Service.Sample`** and **`GroupDocs.Viewer.UI.SelfHost.Api.App.Sample`** run together. Start the API service first, it runs at `https://localhost:5003` and `http://localhost:5002`. Then start the UI app and open it at `https://localhost:5001`.
- **`GroupDocs.Viewer.UI.Sample.StaticContentMode.Generator`** is a console app that generates the content for **`GroupDocs.Viewer.UI.Sample.StaticContentMode`**. The content is already generated, so you only need the generator when you change the documents. Run it, copy its `Content` folder to the `StaticContentMode` sample, then run the sample.

## Prerequisites

- .NET 10 SDK
- For `GroupDocs.Viewer.UI.Sample.SystemWeb`: Windows with .NET Framework 4.8 and IIS Express, which comes with Visual Studio
- A license file to remove the evaluation limitations, see the note on the start page of each sample
- Client ID and Client Secret for the GroupDocs Cloud sample

## Notes

- In case you would like to configure the specific sample, check `Program.cs` file, or `Global.asax.cs` in `GroupDocs.Viewer.UI.Sample.SystemWeb`
- `GroupDocs.Viewer.UI.Sample`, `GroupDocs.Viewer.UI.Sample.ViewAsPng` and `GroupDocs.Viewer.UI.Sample.AzureCustomDomain` provide a Dockerfile
- `GroupDocs.Viewer.UI.Sample.AzureCustomDomain` also includes Docker Compose with Nginx for testing custom domains locally
- Please let us know if you can't find the example you're looking for by posting an issue