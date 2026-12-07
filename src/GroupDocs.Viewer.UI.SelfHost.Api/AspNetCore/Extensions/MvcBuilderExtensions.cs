using System;
using System.Reflection;
using GroupDocs.Viewer.UI.Api.Controllers;
using GroupDocs.Viewer.UI.SelfHost.Api.Configuration;
using GroupDocs.Viewer.UI.SelfHost.Api.Validation;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace Microsoft.Extensions.DependencyInjection
{
    public static class MvcBuilderExtensions
    {
        public static GroupDocsViewerUIApiBuilder AddGroupDocsViewerSelfHostApi(this IMvcBuilder builder,
            Action<Config> setupConfig = null)
        {
            // GroupDocs.Viewer API Registration
            builder.PartManager.ApplicationParts.Add(new AssemblyPart(
                Assembly.GetAssembly(typeof(ViewerController))));

            builder.Services.AddGroupDocsViewerSelfHostApiServices(setupConfig);

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<GroupDocs.Viewer.UI.Api.Filters.ResponseCacheFilter>();

            builder.Services.AddHostedService<ConfigurationValidator>();
            builder.Services.AddHostedService<ServiceRegistrationValidator>();

            return new GroupDocsViewerUIApiBuilder(builder.Services);
        }
    }
}
