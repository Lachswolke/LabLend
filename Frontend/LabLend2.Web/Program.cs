using System.Net;

var builder = WebApplication.CreateBuilder(args);
var backend = new Uri(builder.Configuration["Backend:BaseUrl"] ?? "http://localhost:5080");
if (!backend.IsAbsoluteUri || backend.Scheme is not ("http" or "https"))
    throw new InvalidOperationException("Backend:BaseUrl must be an absolute HTTP(S) URL.");

builder.Services.AddHttpClient("LabLend", client =>
{
    client.BaseAddress = backend;
    client.Timeout = TimeSpan.FromSeconds(30);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseCookies = false
});

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// Same-origin API forwarding. The destination is configured by the host, never by the browser.
app.MapMethods("/api/{**path}", ["GET", "POST", "PUT", "DELETE"], async (
    HttpContext context, IHttpClientFactory clients) =>
{
    var cancellation = context.RequestAborted;
    var target = context.Request.Path.ToUriComponent() + context.Request.QueryString.ToUriComponent();
    using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), target);
    request.Headers.Accept.ParseAdd("application/json, application/problem+json");
    if (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method))
    {
        if (context.Request.ContentType is not null)
        {
            request.Content = new StreamContent(context.Request.Body);
            request.Content.Headers.TryAddWithoutValidation("Content-Type", context.Request.ContentType);
        }
    }

    HttpResponseMessage response;
    try
    {
        response = await clients.CreateClient("LabLend")
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
    }
    catch (HttpRequestException)
    {
        await Results.Problem(statusCode: 502, title: "Backend nicht erreichbar.").ExecuteAsync(context);
        return;
    }
    catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
    {
        await Results.Problem(statusCode: 504, title: "Backend antwortet nicht rechtzeitig.").ExecuteAsync(context);
        return;
    }

    using (response)
    {
        context.Response.StatusCode = (int)response.StatusCode;
        if (response.Content.Headers.ContentType is { } contentType)
            context.Response.ContentType = contentType.ToString();
        if (response.Headers.Location is { } location)
        {
            // Keep resource links on the same origin when the API returns absolute URLs.
            context.Response.Headers.Location = location.IsAbsoluteUri ? location.PathAndQuery : location.ToString();
        }
        if (response.StatusCode != HttpStatusCode.NoContent)
            await response.Content.CopyToAsync(context.Response.Body, cancellation);
    }
});

app.Run();
