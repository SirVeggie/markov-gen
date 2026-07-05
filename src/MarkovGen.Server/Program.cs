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
            Input = input ?? [],
            Avoid = avoid ?? [],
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

Console.Error.WriteLine($"MarkovGen server loaded model from {modelPath}");
app.Run();
