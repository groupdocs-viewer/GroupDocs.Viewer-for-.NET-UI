using System.Text;
using GroupDocs.Viewer.UI.Api.Configuration;
using GroupDocs.Viewer.UI.Api.Configuration.Implementation;
using GroupDocs.Viewer.UI.Api.Controllers;
using GroupDocs.Viewer.UI.Api.Filters;
using GroupDocs.Viewer.UI.Api.Utils;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.Golden
{
    /// <summary>
    /// Sends the golden requests to the controller over HTTP and checks the responses the client gets.
    /// </summary>
    public class AspNetCoreGoldenTests
    {
        public static IEnumerable<object[]> Names => GoldenCases.Names;

        [Theory]
        [MemberData(nameof(Names))]
        public async Task Response_ShouldMatchGoldenCase(string name)
        {
            var goldenCase = GoldenCases.Get(name);

            await using var app = CreateApp(goldenCase);
            await app.StartAsync();

            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First() + "/viewer-api/") };
            using var request = CreateRequest(goldenCase);
            using var response = await client.SendAsync(request);

            goldenCase.AssertResponse(
                (int)response.StatusCode,
                GetHeader(response.Content.Headers, "Content-Type"),
                await response.Content.ReadAsByteArrayAsync(),
                GetHeader(response.Headers, "Cache-Control"),
                GetHeader(response.Headers, "Pragma"),
                GetHeader(response.Content.Headers, "Content-Disposition"));

            await app.StopAsync();
        }

        private static WebApplication CreateApp(GoldenCase goldenCase)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();

            // NOTE: the services AddGroupDocsViewerSelfHostApi registers, with the golden documents and storage
            builder.Services
                .AddControllers()
                .AddApplicationPart(typeof(ViewerController).Assembly);
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ResponseCacheFilter>();
            builder.Services.AddSingleton<IOptionsProvider, InMemoryOptionsProvider>();
            builder.Services.AddTransient<IApiUrlBuilder, ApiUrlBuilder>();
            builder.Services.AddSingleton<IFileNameResolver, FilePathFileNameResolver>();
            builder.Services.AddSingleton<ISearchTermResolver, SearchTermResolver>();
            builder.Services.AddSingleton<IErrorMessageProvider, ExceptionMessageProvider>();
            builder.Services.AddSingleton<IViewer, GoldenViewer>();
            builder.Services.AddSingleton<IFileStorage, GoldenFileStorage>();
            builder.Services.Configure<Config>(config => goldenCase.SetupConfig?.Invoke(config));

            var app = builder.Build();
            app.Urls.Add("http://127.0.0.1:0");
            app.MapGroupDocsViewerApi();

            return app;
        }

        private static HttpRequestMessage CreateRequest(GoldenCase goldenCase)
        {
            var request = new HttpRequestMessage(new HttpMethod(goldenCase.Method), goldenCase.Path);

            // NOTE: the Accept header of the UI's requests
            request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");

            if (goldenCase.IsForm)
            {
                var form = new MultipartFormDataContent();
                foreach (var field in goldenCase.FormFields ?? new Dictionary<string, string>())
                    form.Add(new StringContent(field.Value), field.Key);

                if (goldenCase.FormFile is { } file)
                    form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(file.Content)), "file", file.FileName);

                request.Content = form;
            }
            else if (goldenCase.Body != null)
            {
                request.Content = new StringContent(goldenCase.Body, goldenCase.BodyEncoding, goldenCase.BodyContentType);
            }

            return request;
        }

        // NOTE: the raw header value, as the server sent it
        private static string? GetHeader(System.Net.Http.Headers.HttpHeaders headers, string name) =>
            headers.NonValidated.TryGetValues(name, out var values) ? values.ToString() : null;
    }
}
