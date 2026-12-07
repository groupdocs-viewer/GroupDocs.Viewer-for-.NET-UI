using System.Web.Routing;
using GroupDocs.Viewer.UI.Api.Endpoints;
using GroupDocs.Viewer.UI.Api.Tests.Golden;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Endpoints;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.SystemWeb
{
    /// <summary>
    /// The viewer's routes among the routes of an MVC or WebForms app.
    /// </summary>
    public class RouteCollectionTests
    {
        [Fact]
        public void ViewerRoutes_ShouldComeBeforeRoutesOfApp()
        {
            var routes = new RouteCollection();
            routes.Add("Default", CreateMvcRoute());

            MapViewer(routes);

            Assert.IsType<ViewerApiRoute>(GetRoute(routes, "http://localhost/viewer-api/view-data"));
            Assert.IsType<ViewerUIRoute>(GetRoute(routes, "http://localhost/viewer"));
            Assert.IsType<ViewerUIRoute>(GetRoute(routes, "http://localhost/viewer/main.js"));
            Assert.Same(routes["Default"], GetRoute(routes, "http://localhost/home/index"));
        }

        // NOTE: Url.Action, Html.ActionLink and RedirectToAction look for the first route that gives a URL
        [Fact]
        public void GetVirtualPath_ShouldNeverPickViewerRoutes()
        {
            var routes = new RouteCollection();
            routes.Add("Default", CreateMvcRoute());
            MapViewer(routes);

            var requestContext = new RequestContext(FakeHttpContext.Get("http://localhost/home/index"), new RouteData());

            var homePath = routes.GetVirtualPath(requestContext, new RouteValueDictionary { ["controller"] = "Home", ["action"] = "About" });
            var viewerPath = routes.GetVirtualPath(requestContext,
                new RouteValueDictionary { ["gdvApiMethod"] = "view-data", ["gdvFilePath"] = "main.js" });

            Assert.Same(routes["Default"], homePath!.Route);
            Assert.Equal("/Home/About", homePath.VirtualPath);
            Assert.Same(routes["Default"], viewerPath!.Route);
        }

        [Fact]
        public void GetVirtualPath_WithViewerRoutesOnly_ShouldGiveNoPath()
        {
            var routes = new RouteCollection();
            MapViewer(routes);

            var requestContext = new RequestContext(FakeHttpContext.Get("http://localhost/viewer"), new RouteData());

            Assert.Null(routes.GetVirtualPath(requestContext, new RouteValueDictionary()));
            Assert.Null(routes.GetVirtualPath(requestContext, new RouteValueDictionary { ["gdvApiMethod"] = "view-data" }));
        }

        // NOTE: the UI's route takes every URL under UIPath, so the API's routes must come first when they are under it
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ApiUnderUIPath_ShouldBeRoutedToApi(bool mapUIFirst)
        {
            var routes = new RouteCollection();
            var services = CreateServices();

            if (mapUIFirst)
                routes.MapGroupDocsViewerUI(services, options => options.ApiEndpoint = "/viewer/api");
            routes.MapGroupDocsViewerApi(services, options => options.ApiPath = "/viewer/api");
            if (!mapUIFirst)
                routes.MapGroupDocsViewerUI(services, options => options.ApiEndpoint = "/viewer/api");

            Assert.IsType<ViewerApiRoute>(GetRoute(routes, "http://localhost/viewer/api/view-data"));
            Assert.IsType<ViewerUIRoute>(GetRoute(routes, "http://localhost/viewer/api/unknown"));
            Assert.IsType<ViewerUIRoute>(GetRoute(routes, "http://localhost/viewer/main.js"));
        }

        [Fact]
        public void SeveralViewers_ShouldEachHaveTheirRoutes()
        {
            var routes = new RouteCollection();
            var services = CreateServices();

            routes.MapGroupDocsViewerUI(services, options =>
            {
                options.UIPath = "/docs";
                options.ApiEndpoint = "/docs-api";
            });
            routes.MapGroupDocsViewerApi(services, options => options.ApiPath = "/docs-api");
            MapViewer(routes);

            Assert.IsType<ViewerUIRoute>(GetRoute(routes, "http://localhost/docs/main.js"));
            Assert.IsType<ViewerApiRoute>(GetRoute(routes, "http://localhost/docs-api/list-dir"));
            Assert.IsType<ViewerUIRoute>(GetRoute(routes, "http://localhost/viewer/main.js"));
            Assert.IsType<ViewerApiRoute>(GetRoute(routes, "http://localhost/viewer-api/list-dir"));
        }

        private static void MapViewer(RouteCollection routes)
        {
            var services = CreateServices();

            routes.MapGroupDocsViewerUI(services);
            routes.MapGroupDocsViewerApi(services);
        }

        private static IServiceProvider CreateServices()
        {
            var services = new ServiceCollection();
            services.AddGroupDocsViewerUI();
            services.AddSingleton<IFileStorage, GoldenFileStorage>();

            return services.BuildServiceProvider();
        }

        // NOTE: the route of MVC's project template, with a handler that does nothing
        private static Route CreateMvcRoute() =>
            new Route("{controller}/{action}/{id}",
                new RouteValueDictionary { ["controller"] = "Home", ["action"] = "Index", ["id"] = "" },
                new StopRoutingHandler());

        private static RouteBase? GetRoute(RouteCollection routes, string url) =>
            routes.GetRouteData(FakeHttpContext.Get(url))?.Route;
    }
}
