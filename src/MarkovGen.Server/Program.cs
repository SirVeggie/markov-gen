using MarkovGen.Core;
using MarkovGen.Server;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

ServerOptions serverOptions = builder.Configuration
    .GetSection(ServerOptions.SectionName)
    .Get<ServerOptions>() ?? new ServerOptions();

string modelPath = ModelPathResolver.Resolve(serverOptions.ModelPath, builder.Environment.ContentRootPath);
LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

builder.Services.AddSingleton(serverOptions);
builder.Services.AddSingleton(loaded);
builder.Services.AddSingleton<MarkovGenerationService>();

WebApplication app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/generate", (GenerateRequest request, MarkovGenerationService service) => {
    try {
        GenerateResponse response = service.Generate(request);
        return Results.Ok(response);
    } catch (ArgumentException ex) {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/api/generate", (
    string[]? input,
    string[]? avoid,
    int? count,
    long? seed,
    double? temperature,
    double? repetitionPenalty,
    string? format,
    MarkovGenerationService service) => {
    try {
        GenerateResponse response = service.Generate(new GenerateRequest {
            Input = ParseQueryGuidanceTokens(input),
            Avoid = ParseQueryGuidanceTokens(avoid),
            Count = count,
            Seed = seed,
            Temperature = temperature,
            RepetitionPenalty = repetitionPenalty,
            Format = format,
        });
        return Results.Ok(response);
    } catch (ArgumentException ex) {
        return Results.BadRequest(new { error = ex.Message });
    }
});

static IReadOnlyList<WeightedTokenRequest> ParseQueryGuidanceTokens(string[]? values) {
    if (values is null || values.Length == 0) {
        return [];
    }

    WeightedTokenRequest[] tokens = new WeightedTokenRequest[values.Length];
    for (int i = 0; i < values.Length; i++) {
        WeightedToken parsed = WeightedToken.Parse(values[i]);
        tokens[i] = new WeightedTokenRequest {
            Token = parsed.Token,
            Weight = parsed.Weight,
        };
    }

    return tokens;
}

Console.Error.WriteLine($"MarkovGen server loaded model from {modelPath}");
app.Run();
