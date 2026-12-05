using System.Text.Json;
using System.Text.Json.Serialization;
using P2PSearch.Core.Benchmarking;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Network;

namespace P2PSearch.App.Web;

public static class WebServerHost
{
    private static readonly JsonSerializerOptions SseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task RunAsync(string[] args)
    {
        string contentRoot = ResolveContentRoot();
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ContentRootPath = contentRoot
        });

        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        builder.Services.AddSingleton<TopologyStore>();

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
        {
            builder.WebHost.UseUrls("http://localhost:5050");
        }

        WebApplication app = builder.Build();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        MapApiEndpoints(app);

        Console.WriteLine("P2P Search Simulator Web UI running at http://localhost:5050");
        await app.RunAsync().ConfigureAwait(false);
    }

    private static void MapApiEndpoints(WebApplication app)
    {
        app.MapGet("/api/topologies", (TopologyStore store) =>
            Results.Ok(store.ListAvailableFiles()));

        app.MapGet("/api/topology", (TopologyStore store) =>
            Results.Ok(store.GetCurrentState()));

        app.MapPost("/api/topology/load/{fileName}", (string fileName, TopologyStore store) =>
        {
            TopologyLoadOutcome outcome = store.TryLoadFromFile(fileName);
            return outcome.IsSuccess
                ? Results.Ok(outcome.State)
                : Results.BadRequest(new { errors = outcome.Errors });
        });

        app.MapPost("/api/topology/parse", (LoadTopologyTextRequest request, TopologyStore store) =>
        {
            TopologyLoadOutcome outcome = store.TryLoadFromText(request.Name, request.Content);
            return outcome.IsSuccess
                ? Results.Ok(outcome.State)
                : Results.BadRequest(new { errors = outcome.Errors });
        });

        app.MapPost("/api/nodes/{nodeId}/status", (string nodeId, ToggleNodeRequest request, TopologyStore store) =>
        {
            if (!store.TrySetNodeOnline(nodeId, request.IsOnline))
            {
                return Results.NotFound(new { error = $"Node '{nodeId}' not found." });
            }

            return Results.Ok(store.GetCurrentState());
        });

        app.MapGet("/api/search/stream", StreamSearchAsync);

        app.MapPost("/api/compare", async (CompareAlgorithmsRequest request, TopologyStore store, CancellationToken ct) =>
        {
            if (request.TimeToLive < 0)
            {
                return Results.BadRequest(new { error = "TTL must be non-negative." });
            }

            int trials = Math.Clamp(request.Trials, 1, 100);
            PeerNetwork network = store.GetActiveNetwork();

            try
            {
                AlgorithmBenchmarkStats flooding = await BenchmarkRunner.RunAlgorithmTrialsAsync(
                    network,
                    request.OriginNodeId,
                    request.ResourceId,
                    request.TimeToLive,
                    SearchAlgorithmType.Flooding,
                    trials: 1,
                    ct).ConfigureAwait(false);

                AlgorithmBenchmarkStats randomWalk = await BenchmarkRunner.RunAlgorithmTrialsAsync(
                    network,
                    request.OriginNodeId,
                    request.ResourceId,
                    request.TimeToLive,
                    SearchAlgorithmType.RandomWalk,
                    trials,
                    ct).ConfigureAwait(false);

                return Results.Ok(new ComparisonResponse(
                    request.OriginNodeId,
                    request.ResourceId,
                    request.TimeToLive,
                    flooding,
                    randomWalk));
            }
            catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });
    }

    private static async Task StreamSearchAsync(
        HttpContext context,
        TopologyStore store,
        string nodeId,
        string resourceId,
        int ttl,
        string algo,
        int hopDelayMs = 300)
    {
        SearchAlgorithmType algorithm;
        try
        {
            algorithm = SearchAlgorithmParser.Parse(algo);
        }
        catch (ArgumentException exception)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = exception.Message }, context.RequestAborted)
                .ConfigureAwait(false);
            return;
        }

        context.Response.Headers.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Connection = "keep-alive";

        var sseObserver = new SseEventObserver();
        var request = new SearchRequest(
            nodeId,
            resourceId,
            ttl,
            algorithm,
            Math.Clamp(hopDelayMs, 0, 2000));

        PeerNetwork network = store.GetActiveNetwork();
        Task<SearchResult> searchTask = RunObservedSearchAsync(network, request, sseObserver, context.RequestAborted);

        try
        {
            await foreach (SearchEvent searchEvent in sseObserver.Reader.ReadAllAsync(context.RequestAborted)
                .ConfigureAwait(false))
            {
                await WriteSseMessageAsync(context.Response, "searchEvent", searchEvent, context.RequestAborted)
                    .ConfigureAwait(false);
            }

            SearchResult finalResult = await searchTask.ConfigureAwait(false);
            await WriteSseMessageAsync(context.Response, "searchResult", finalResult, context.RequestAborted)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            await WriteSseMessageAsync(
                context.Response,
                "searchError",
                new { error = exception.Message },
                CancellationToken.None).ConfigureAwait(false);
        }
    }

    private static async Task<SearchResult> RunObservedSearchAsync(
        PeerNetwork network,
        SearchRequest request,
        SseEventObserver observer,
        CancellationToken cancellationToken)
    {
        try
        {
            return await network.ExecuteSearchAsync(request, observer, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            observer.Complete();
        }
    }

    private static async Task WriteSseMessageAsync(
        HttpResponse response,
        string eventName,
        object payload,
        CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(payload, SseJsonOptions);
        await response.WriteAsync($"event: {eventName}\ndata: {json}\n\n", cancellationToken).ConfigureAwait(false);
        await response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string ResolveContentRoot()
    {
        string cwd = Directory.GetCurrentDirectory();
        if (Directory.Exists(Path.Combine(cwd, "wwwroot")))
        {
            return cwd;
        }

        string appRelative = Path.Combine(cwd, "src", "P2PSearch.App");
        if (Directory.Exists(Path.Combine(appRelative, "wwwroot")))
        {
            return appRelative;
        }

        return AppContext.BaseDirectory;
    }
}
