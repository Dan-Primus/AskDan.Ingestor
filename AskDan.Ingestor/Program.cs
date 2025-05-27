using AskDan.Ingestor.configs;
using AskDan.Ingestor.Models;
using AskDan.Ingestor.Services;
using Serilog;
using static System.Net.WebRequestMethods;

var builder = WebApplication.CreateBuilder(args);

string configDirectory = builder.Configuration["ConfigDirectory"]
                         ?? Environment.GetEnvironmentVariable("ASKDAN_CONFIG_DIR")
                         ?? "configs";

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Add access to config directory for services that need it
builder.Services.AddSingleton(new ConfigDirectoryProvider(configDirectory));
builder.Services.Configure<IngestionOptions>(
    builder.Configuration.GetSection("IngestionOptions"));

// Register background ingestion worker and services
builder.Services.AddHostedService<IngestionWorker>();
builder.Services.AddSingleton<ChunkerService>();
builder.Services.AddSingleton<FingerprintService>();
builder.Services.AddSingleton<ChromaSyncService>();
builder.Services.AddHttpClient<ChromaSyncService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:8001"); // embed server URL
});

builder.Services.AddSingleton<EmbedderClient>();

// Optional: Add API controllers and Swagger UI
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddRazorPages();
builder.Services.AddHttpClient<EmbedderClient>(client =>
{
    client.BaseAddress = new Uri("http://localhost:8001");
});


var app = builder.Build();

// Middleware: Swagger & routing
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers(); // Hook up optional API routes
app.MapRazorPages();

//This is a test of the local Embedding Server
//using var scope = app.Services.CreateScope();
//var embedder = scope.ServiceProvider.GetRequiredService<EmbedderClient>();

//var testText = "public class CustomerController { }";
//var vector = await embedder.EmbedTextAsync(testText);

//Console.WriteLine($"Vector length: {vector.Length}");
//Console.WriteLine($"First 5 values: {string.Join(", ", vector.Take(5))}");


app.Run();

//7157
//http://localhost:5230/configs
//http://localhost:5230/config/reload
//http://localhost:5230/swagger