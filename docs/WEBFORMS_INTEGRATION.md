# Using GroupDocs.Viewer.UI in ASP.NET Web Forms and MVC 5 apps

GroupDocs.Viewer.UI runs in ASP.NET apps on .NET Framework, Web Forms and MVC 5 alike, with the same packages as in ASP.NET Core apps. The packages `GroupDocs.Viewer.UI`, `GroupDocs.Viewer.UI.SelfHost.Api`, `GroupDocs.Viewer.UI.Api.Local.Storage` and `GroupDocs.Viewer.UI.Api.Local.Cache`, and the two they depend on, target .NET Framework 4.6.2. The viewer maps its UI and API into `RouteTable.Routes`, the routing that Web Forms and MVC share, and serves them with its own HTTP handlers. It needs no Web API, OWIN or MVC.

See the [System.Web sample](../samples/GroupDocs.Viewer.UI.Sample.SystemWeb/) for a complete app.

## Requirements

- .NET Framework 4.6.2 or later
- IIS or IIS Express with the integrated pipeline, the default of new application pools
- `<httpRuntime targetFramework="4.6.2" />` or later in `web.config`. The viewer's API handles requests asynchronously, which needs the request handling of ASP.NET 4.5 or later.
- A 64-bit process. The build copies the 64-bit `harfbuzz.dll` of GroupDocs.Viewer to `bin` unless the project targets x86. IIS application pools run 64-bit unless *Enable 32-Bit Applications* is on. Visual Studio starts the 64-bit IIS Express when *Use the 64 bit version of IIS Express* is checked in its web project options. In a 32-bit process, which isn't tested, set `<PreferredNativeHarfBuzz>x86</PreferredNativeHarfBuzz>` in the project file to get the 32-bit library.

## Install the packages

```powershell
Install-Package GroupDocs.Viewer.UI
Install-Package GroupDocs.Viewer.UI.SelfHost.Api
Install-Package GroupDocs.Viewer.UI.Api.Local.Storage
Install-Package GroupDocs.Viewer.UI.Api.Local.Cache
```

In `packages.config` projects NuGet also adds the handler for the UI's files and the binding redirects to `web.config`. In `PackageReference` projects add them yourself, see [web.config](#webconfig).

## Map the viewer

Register the viewer's services and map its UI and API in `Application_Start` of `Global.asax.cs`. The viewer gets a service collection of its own: the app's other code doesn't need one.

```csharp
using System;
using System.Web;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;

public class Global : HttpApplication
{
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

        // RouteConfig.RegisterRoutes(RouteTable.Routes); and the rest of the app's setup
    }
}
```

The options are the ones of ASP.NET Core apps: `AddGroupDocsViewerUI(config => ...)` sets the UI, `AddGroupDocsViewerSelfHostApi(config => ...)` the rendering. Open `/viewer` to see the viewer, and `/viewer/?file=report.docx` to open a document.

- The viewer's routes go before the app's routes, so MVC's `{controller}/{action}/{id}` doesn't take their URLs, and `Url.Action` and `RouteUrl` never return them. The methods can be called before or after `RouteConfig.RegisterRoutes`.
- The UI takes every URL under `UIPath` and answers 404 for files it doesn't have. A controller or a page at that path, such as an MVC `ViewerController` at `/viewer`, isn't reachable: pick another `UIPath`.
- `UIPath` can't be the root of the app, or the path of a folder or file that exists in the app.
- The viewer runs in a virtual directory too. Its URLs then start with the virtual directory, for example `/app/viewer`.

## web.config

### The handler for the UI's files

IIS serves URLs that end in a file extension, such as `/viewer/main.js`, as static files before ASP.NET sees them. This handler passes the URLs under `UIPath` to ASP.NET. Its `path` is `UIPath` without the leading `/`, followed by `/*`:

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

- NuGet adds it in `packages.config` projects. If you change `UIPath`, change `path` too. An update of the package keeps the changed path, and uninstalling the package removes the handler only if its path is still `viewer/*`.
- The `<remove>` keeps an app in a virtual directory working when its parent app has the same handler.
- Without the handler, the viewer page shows the handler to add instead of the viewer.
- A `UIPath` that ends in `.ashx`, such as `/viewer.ashx`, needs no handler: ASP.NET handles those URLs anyway.

The API's URLs, such as `/viewer-api/view-data`, have no file extension and need no handler.

### Binding redirects

The packages depend on the Microsoft.Extensions 6.0 libraries and on the dependencies of GroupDocs.Viewer, whose assembly versions differ from the ones their callers were built against. The app needs these redirects:

```xml
<runtime>
  <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1">
    <dependentAssembly>
      <assemblyIdentity name="System.Buffers" publicKeyToken="cc7b13ffcd2ddd51" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-4.0.5.0" newVersion="4.0.5.0" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="System.Memory" publicKeyToken="cc7b13ffcd2ddd51" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-4.0.5.0" newVersion="4.0.5.0" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="System.Numerics.Vectors" publicKeyToken="b03f5f7f11d50a3a" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-4.1.6.0" newVersion="4.1.6.0" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="System.Runtime.CompilerServices.Unsafe" publicKeyToken="b03f5f7f11d50a3a" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.3.0" newVersion="6.0.3.0" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="System.Text.Encodings.Web" publicKeyToken="cc7b13ffcd2ddd51" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.0.1" newVersion="6.0.0.1" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="Microsoft.Extensions.Caching.Abstractions" publicKeyToken="adb9793829ddae60" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.0.1" newVersion="6.0.0.1" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="Microsoft.Extensions.Configuration.Abstractions" publicKeyToken="adb9793829ddae60" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.0.1" newVersion="6.0.0.1" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="Microsoft.Extensions.Logging.Abstractions" publicKeyToken="adb9793829ddae60" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.0.4" newVersion="6.0.0.4" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="Microsoft.Extensions.Options" publicKeyToken="adb9793829ddae60" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.0.1" newVersion="6.0.0.1" />
    </dependentAssembly>
    <dependentAssembly>
      <assemblyIdentity name="Microsoft.Extensions.Primitives" publicKeyToken="adb9793829ddae60" culture="neutral" />
      <bindingRedirect oldVersion="0.0.0.0-6.0.0.1" newVersion="6.0.0.1" />
    </dependentAssembly>
  </assemblyBinding>
</runtime>
```

- In `packages.config` projects the GroupDocs.Viewer packages add the first five, and one for System.Security.Cryptography.Pkcs. Visual Studio's NuGet adds the others when it installs the packages, unless the `bindingRedirects` section of `NuGet.Config` sets `skip` to `true`. Check that `web.config` has all ten.
- In `PackageReference` projects NuGet doesn't change `web.config`: add the ten yourself. Packages that the app uses besides the viewer may need newer versions, so keep the highest `newVersion` when the app already redirects an assembly.

The Microsoft.Extensions 6.0 libraries are the oldest versions the packages accept. Microsoft no longer supports that line, and an app can move to a newer one: version 10.0 works with the viewer.

- Update the Microsoft.Extensions packages that the viewer references, which brings their dependencies along: DependencyInjection, Options, Logging.Abstractions, Configuration.Binder and Caching.Memory.
- Update the redirects to the new versions. A few more assemblies need one, such as Microsoft.Bcl.AsyncInterfaces and System.Threading.Tasks.Extensions. Visual Studio's NuGet does this in `packages.config` projects. In `PackageReference` projects set each `newVersion` to the version of the assembly in `bin`, which PowerShell shows with `[Reflection.AssemblyName]::GetAssemblyName("$PWD\bin\Microsoft.Extensions.Options.dll").Version`.
- Keep System.Text.Json at 6.0.11. A newer version needs a newer System.Text.Encodings.Web, and each install or update of GroupDocs.Viewer in a `packages.config` project sets that redirect back to 6.0.0.1.

### Upload limits

The viewer's upload button sends the file in one request. ASP.NET accepts 4 MB by default and IIS 28.6 MB. To allow 50 MB:

```xml
<system.web>
  <!-- in kilobytes -->
  <httpRuntime targetFramework="4.8" maxRequestLength="51200" />
</system.web>
<system.webServer>
  <security>
    <requestFiltering>
      <!-- in bytes -->
      <requestLimits maxAllowedContentLength="52428800" />
    </requestFiltering>
  </security>
</system.webServer>
```

Uploading a file from a URL isn't supported on .NET Framework: the API answers that it isn't supported.

## Documents, cache and license

Keep the documents, the cache and the license in `App_Data` or outside the site. IIS doesn't serve `App_Data`, while it serves other folders of the site, documents included, to anyone who knows their URLs.

The documents folder must exist: the viewer doesn't create it. When the folder passed to `AddLocalStorage` doesn't exist, `MapGroupDocsViewerApi` logs a warning with its path, and listing and uploading documents fail until the folder is created. The viewer creates the cache folder when it needs it.

Set the license with `SetLicensePath`, or set the `GROUPDOCS_LIC_PATH` environment variable:

```csharp
services.AddGroupDocsViewerSelfHostApi(config =>
{
    config.SetLicensePath(Server.MapPath("~/App_Data/GroupDocs.Viewer.lic"));
});
```

## Require signed-in users

The viewer doesn't authenticate users, and MVC filters, such as a global `[Authorize]`, don't run for its handlers. To let only signed-in users in, call `RequireAuthorization` on what `MapGroupDocsViewerUI` and `MapGroupDocsViewerApi` return. Apply it to both: applying it to the UI alone leaves the API, and with it every document, open to anyone.

```csharp
RouteTable.Routes.MapGroupDocsViewerUI(viewer)
    .RequireAuthorization("Viewers"); // signed-in users in the Viewers role
RouteTable.Routes.MapGroupDocsViewerApi(viewer)
    .RequireAuthorization("Viewers");
```

- `RequireAuthorization()` lets in every signed-in user.
- `RequireAuthorization("Editors", "Viewers")` lets in signed-in users in one of the roles.
- `RequireAuthorization(context => ...)` lets in the requests for which the function returns `true`.

A request must pass every rule. One that fails gets 401 when the user isn't signed in and 403 when the user is. Forms authentication turns the UI's 401 into a redirect to its login page, but not the API's: the viewer's page reads the API's status.

An `<authorization>` rule in `web.config` also covers the viewer's URLs. With forms authentication it answers the API's requests with a redirect to the login page instead of 401, though. Use `RequireAuthorization` for the API.

## Logging

The viewer logs through the `ILoggerFactory` of its services when there is one, for example after `services.AddLogging(...)` of the Microsoft.Extensions.Logging package. Without one it logs nothing, so you don't see its warnings about the setup either, such as a documents folder that doesn't exist.

## Differences from ASP.NET Core apps

| | ASP.NET Core | ASP.NET (System.Web) |
|---|---|---|
| Setup | `AddControllers().AddGroupDocsViewerSelfHostApi()`, `endpoints.Map...` | `new ServiceCollection().AddGroupDocsViewerSelfHostApi()`, `RouteTable.Routes.Map...` |
| UI's files | Served by the endpoints | Need the handler in `web.config`, or a `UIPath` that ends in `.ashx` |
| Uploading a file from a URL | Supported | Not supported |
| Setup errors | Warnings in the log | An exception at `Map...` for setups that can't work: the classic pipeline, `httpRuntime` below 4.5, `UIPath` on disk, no storage registered. Warnings in the log for the others, such as a missing documents folder |
| Cache headers of the UI's files | None | `Cache-Control: private` |

The API answers the same requests with the same status codes, content types and JSON.

## Troubleshooting

### Errors when the app starts

For setups that can't work, `MapGroupDocsViewerUI` and `MapGroupDocsViewerApi` throw when the app starts. ASP.NET then answers the app's requests with the error, not just the viewer's, until the app restarts. Most fixes restart it: a change to `web.config`, a rebuild, or a change to the application pool. After another fix, such as renaming a folder, save `web.config`.

| Error | Fix |
|---|---|
| "No IFileStorage implementation is registered" | Add a storage provider after `AddGroupDocsViewerSelfHostApi()`, for example `.AddLocalStorage(...)`. |
| "The viewer's UI runs in the integrated pipeline of IIS only", or "The viewer's API runs …" | Set the application pool to the integrated pipeline. |
| "The viewer's API handles requests asynchronously, which needs the request handling of ASP.NET 4.5 or later" | Set `targetFramework` of `httpRuntime`, and remove `aspnet:UseTaskFriendlySynchronizationContext` from `appSettings` if it is false. |
| "The app has a folder or file at /viewer, the UIPath of the viewer's UI" | Rename the folder or file, or set `UIPath` to another path. |
| "The viewer's UI can't be mapped at the root of the app" | Set `UIPath` to a path such as `/viewer`. |
| "The value for customized path can't be null and need to start with / character", for `UIPath` or `ApiPath` | Set a path that starts with `/`, such as `/viewer` or `/viewer-api`. |
| "The value can't be null or empty", for `ApiEndpoint` | Set `ApiEndpoint` to the path of the viewer's API, such as `/viewer-api`. |

### Other problems

| Problem | Cause and fix |
|---|---|
| The viewer page shows a handler to add to `web.config` | IIS served the UI's files as static files. Add the [handler](#the-handler-for-the-uis-files), with the `path` of your `UIPath`. |
| HTTP 500.19, "Cannot add duplicate collection entry" with `GroupDocsViewerUI` | The parent app has the handler too. Put `<remove name="GroupDocsViewerUI" />` before the `<add>`. |
| A warning in the log: "The local storage folder … doesn't exist" | Create the folder, or pass the path of an existing one to `AddLocalStorage`. A folder created while the app runs works without a restart. |
| `list-dir` answers 500 with "File or folder was not found." | The documents folder doesn't exist, or the app can't reach it. When the app starts, the viewer logs a warning that names the folder: see [Logging](#logging). |
| `FileLoadException` or `FileNotFoundException` for System.Memory, Microsoft.Extensions or another dependency | Add the [binding redirects](#binding-redirects). |
| Uploads fail with 413, or with "Maximum request length exceeded" | Raise the [upload limits](#upload-limits). |
| The first document after the app starts takes much longer than the next ones | The first request loads the rendering engine. |
| A document can't be deleted or replaced for a few minutes after it was viewed | The viewer keeps each viewed document open for 5 minutes after its last request. Shorten the time with `config.ConfigureInternalCaching(options => options.SetCacheEntryExpirationTimeoutMinutes(1))` in `AddGroupDocsViewerSelfHostApi`, or turn it off with `options.DisableInternalCache()`, which makes viewing slower. |

## Running the viewer as a separate service

Apps that can't use the packages, such as apps on .NET Framework 4.6.1 or earlier, or in the classic pipeline, can run the viewer as a separate service: the [Docker image](../README.md#running-in-docker), or an ASP.NET Core app with the viewer, such as the [basic sample](../samples/GroupDocs.Viewer.UI.Sample/). Give it the documents in a folder that both apps reach. The app then shows the viewer in an iframe, or links to it:

```html
<iframe src="https://viewer.example.com/?file=report.docx" style="width: 100%; height: 100vh; border: none"></iframe>
```

The service doesn't authenticate users: anyone who reaches it can open the documents in its folder. Keep it on a network that only the app's users reach, or behind a reverse proxy that checks who they are.
