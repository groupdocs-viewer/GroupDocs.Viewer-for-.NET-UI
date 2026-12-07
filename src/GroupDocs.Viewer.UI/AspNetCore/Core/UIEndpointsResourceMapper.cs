using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GroupDocs.Viewer.UI.Configuration;
using GroupDocs.Viewer.UI.Core.Configuration;
using GroupDocs.Viewer.UI.Core.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GroupDocs.Viewer.UI.Core
{
    internal class UIEndpointsResourceMapper
    {
        private readonly IUIResourcesReader _reader;

        public UIEndpointsResourceMapper(IUIResourcesReader reader)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        }

        public IEnumerable<IEndpointConventionBuilder> Map(IEndpointRouteBuilder builder, Options options, Config config)
        {
            var endpoints = new List<IEndpointConventionBuilder>();

            var catalog = UIResourceCatalog.Create(_reader, options, config);

            var uiPathBase = options.UIPath.TrimEnd('/');

            foreach (var resource in catalog.Resources)
            {
                endpoints.Add(builder.MapGet($"{uiPathBase}/{resource.FileName}",  async context =>
                {
                    context.Response.ContentType = resource.ContentType;
                    context.Response.ContentLength = resource.Content.Length;

                    await context.Response.Body.WriteAsync(resource.Content, 0, resource.Content.Length);
                }));
            }

            endpoints.Add(builder.MapGet(options.UIPath, async context =>
            {
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers.TryAdd("Cache-Control", "no-cache, no-store");
                    return Task.CompletedTask;
                });

                // NOTE: ToUriComponent() is what PathString.ToString() returns
                var pathBase = context.Request.PathBase.ToUriComponent();
                var routeValues = context.Request.RouteValues.ToDictionary();
                var content = catalog.RenderIndexPage(pathBase, routeValues);

                context.Response.ContentType = catalog.IndexPage.ContentType;
                await context.Response.WriteAsync(content);
            }));

            foreach (var item in catalog.Stylesheets)
            {
                endpoints.Add(builder.MapGet(item.ResourcePath, async context =>
                {
                    context.Response.ContentType = "text/css";
                    await context.Response.Body.WriteAsync(item.Content, 0, item.Content.Length);
                }));
            }

            foreach (var item in catalog.Scripts)
            {
                endpoints.Add(builder.MapGet(item.ResourcePath, async context =>
                {
                    context.Response.ContentType = "application/javascript";
                    await context.Response.Body.WriteAsync(item.Content, 0, item.Content.Length);
                }));
            }

            return endpoints;
        }
    }
}
