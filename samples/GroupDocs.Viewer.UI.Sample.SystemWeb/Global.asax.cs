using System;
using System.Web;
using System.Web.Routing;
using GroupDocs.Viewer.UI.Core;
using Microsoft.Extensions.DependencyInjection;

namespace GroupDocs.Viewer.UI.Sample.SystemWeb
{
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            var viewerType = ViewerType.HtmlWithEmbeddedResources;

            // NOTE: the viewer's own services, apart from the app's
            var services = new ServiceCollection();

            services.AddGroupDocsViewerUI(config =>
            {
                config.RenderingMode = viewerType.ToRenderingMode();
                config.EnableLanguageSelector = true;
                config.PreloadPages = 3; // Number of pages to create on first request
            });

            services
                .AddGroupDocsViewerSelfHostApi(config =>
                {
                    config.SetViewerType(viewerType);

                    //Trial limitations https://docs.groupdocs.com/viewer/net/evaluation-limitations-and-licensing-of-groupdocs-viewer/
                    //Temporary license can be requested at https://purchase.groupdocs.com/temporary-license
                    //config.SetLicensePath(Server.MapPath("~/App_Data/GroupDocs.Viewer.lic")); // or set environment variable 'GROUPDOCS_LIC_PATH'
                })
                .AddLocalStorage(Server.MapPath("~/App_Data/Files"))
                .AddLocalCache(Server.MapPath("~/App_Data/Cache"));

            var viewer = services.BuildServiceProvider();

            // NOTE: the handler for the UI's files in Web.config must match UIPath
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
    }
}
