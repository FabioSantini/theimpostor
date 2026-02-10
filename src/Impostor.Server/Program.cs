using Azure.Data.Tables;
using Impostor.Server.Hubs;
using Impostor.Server.Services;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container

// Azure Table Storage
var tableStorageConnectionString = builder.Configuration["Azure:TableStorageConnectionString"]
    ?? "UseDevelopmentStorage=true"; // Use Azurite for local development

builder.Services.AddSingleton(new TableServiceClient(tableStorageConnectionString));

// OpenAI (standard API)
var openAiApiKey = builder.Configuration["OpenAI:ApiKey"]
    ?? throw new InvalidOperationException("OpenAI:ApiKey is required");

var openAiModel = builder.Configuration["OpenAI:Model"] ?? "gpt-4o-mini";

builder.Services.AddSingleton(new ChatClient(openAiModel, openAiApiKey));

// Application services
builder.Services.AddSingleton<IStorageService, StorageService>();
builder.Services.AddSingleton<IOpenAIService, OpenAIService>();
builder.Services.AddSingleton<IGameService, GameService>();

// AI Player services
builder.Services.AddSingleton<IAIPlayerService, AIPlayerService>();
builder.Services.AddSingleton<IAIOrchestrator, AIOrchestrator>();

// SignalR - Use Azure SignalR Service if connection string is provided
var signalRConnectionString = builder.Configuration["Azure:SignalRConnectionString"];

var signalRBuilder = builder.Services.AddSignalR()
    .AddMessagePackProtocol(); // More efficient binary protocol

if (!string.IsNullOrEmpty(signalRConnectionString))
{
    signalRBuilder.AddAzureSignalR(signalRConnectionString);
}

// CORS for Blazor client
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            // In development, allow any origin for easier testing
            policy
                .SetIsOriginAllowed(_ => true)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else
        {
            // In production, use configured origins
            policy
                .WithOrigins(
                    builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                    ?? new[] { "https://impostor.azurewebsites.net" })
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    });
});

// Controllers (optional, for REST endpoints if needed)
builder.Services.AddControllers();

// Swagger for development
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();

app.UseRouting();

// Serve static files (for Blazor WASM)
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

// Map SignalR hub
app.MapHub<GameHub>("/gamehub");

// Map controllers
app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

// Fallback to index.html for Blazor routing
app.MapFallbackToFile("index.html");

app.Run();
