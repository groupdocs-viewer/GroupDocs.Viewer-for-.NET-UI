# ASP.NET (System.Web) Viewer Sample

This sample runs GroupDocs.Viewer.UI in an ASP.NET app on .NET Framework 4.8. WebForms and MVC apps are both built on ASP.NET, so they set up the viewer the same way: in `Global.asax.cs`, with the routes of `RouteTable.Routes`. The packages are the ones the ASP.NET Core samples use.

## What This Sample Shows

- The viewer's UI at `/viewer` and its API at `/viewer-api`, mapped in `Application_Start`
- Self-host API rendering documents as HTML with embedded resources
- Local file storage (`App_Data/Files`) and local file cache (`App_Data/Cache`), which IIS doesn't serve
- The handler in `Web.config` that passes the URLs of the UI's files to ASP.NET
- The binding redirects the app needs

## Prerequisites

- Windows with .NET Framework 4.8 and IIS Express (it comes with Visual Studio)
- .NET SDK 6.0 or later, to build the project

## Running

```bash
cd samples/GroupDocs.Viewer.UI.Sample.SystemWeb
dotnet run -property:EnableNetFramework=true
```

`dotnet run` builds the app and starts it in IIS Express. Open `http://localhost:5000`.

## Setup

```csharp
// Global.asax.cs
protected void Application_Start(object sender, EventArgs e)
{
    var services = new ServiceCollection();

    services.AddGroupDocsViewerUI();

    services.AddGroupDocsViewerSelfHostApi()
        .AddLocalStorage(Server.MapPath("~/App_Data/Files"))
        .AddLocalCache(Server.MapPath("~/App_Data/Cache"));

    var viewer = services.BuildServiceProvider();

    RouteTable.Routes.MapGroupDocsViewerUI(viewer, options =>
    {
        options.UIPath = "/viewer";
        options.ApiEndpoint = "/viewer-api";
    });
    RouteTable.Routes.MapGroupDocsViewerApi(viewer, options =>
    {
        options.ApiPath = "/viewer-api";
    });
}
```

### Web.config

IIS serves URLs that end in a file extension, such as `/viewer/main.js`, as static files. This handler passes the URLs under the UI's path to ASP.NET. Its `path` must match `UIPath`:

```xml
<system.webServer>
  <handlers>
    <remove name="GroupDocsViewerUI" />
    <add name="GroupDocsViewerUI" path="viewer/*" verb="GET,HEAD"
         type="System.Web.Handlers.TransferRequestHandler"
         preCondition="integratedMode,runtimeVersionv4.0" />
  </handlers>
</system.webServer>
```

Without the handler, the UI's files don't load and the page at `/viewer` shows the handler to add. A `UIPath` that ends in `.ashx`, such as `/viewer.ashx`, needs no handler.

The app also needs:

- `<httpRuntime targetFramework="4.8" />`. The viewer's API handles requests asynchronously, which needs `targetFramework` 4.5 or later.
- The integrated pipeline in the application pool, the default of IIS and IIS Express.
- The binding redirects in `Web.config`. In `packages.config` projects the GroupDocs.Viewer package adds the first five, so copy the other five. In `PackageReference` projects copy all ten, because NuGet doesn't change `Web.config` there.
- Higher upload limits for documents over 4 MB: `maxRequestLength` of `httpRuntime`, in kilobytes, and above 28.6 MB also `maxAllowedContentLength` of `requestLimits`, in bytes. The sample allows 50 MB.

### Requiring Signed-In Users

MVC filters, such as a global `[Authorize]`, don't run for the viewer's handlers. To let only signed-in users in, call `RequireAuthorization()` on what `MapGroupDocsViewerUI` and `MapGroupDocsViewerApi` return. A request that fails gets 401, or 403 when the user is signed in.

```csharp
RouteTable.Routes.MapGroupDocsViewerUI(viewer)
    .RequireAuthorization("viewer"); // users in the "viewer" role
RouteTable.Routes.MapGroupDocsViewerApi(viewer)
    .RequireAuthorization("viewer");
```

Apply it to both. Applying it to the UI alone leaves the API, and with it every document, open to anyone.

### Licensing

By default the sample runs in trial mode. To use a license:

```csharp
config.SetLicensePath(Server.MapPath("~/App_Data/GroupDocs.Viewer.lic"));
// or set the GROUPDOCS_LIC_PATH environment variable
```

## Adding Documents

Place document files in the `App_Data/Files` directory. They will appear in the viewer's file browser.
