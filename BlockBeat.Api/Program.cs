using System.Text.Json;
using System.Text.Json.Serialization;
using BlockBeat.Api.Hubs;
using BlockBeat.Api.Services;
using BlockBeat.Application;
using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

builder.Services.AddSingleton<IAssetGroupSubscriptionTracker, AssetGroupSubscriptionTracker>();
builder.Services.AddSingleton<IAlertNotificationPublisher, AlertSignalRPublisher>();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});
builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddHostedService<CryptoTickerWorker>();

// Allow any origin for development
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .SetIsOriginAllowed(origin => true) // allow any origin
            .AllowCredentials(); // needed for SignalR
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors();

app.MapControllers();
app.MapHub<CryptoHub>("/crypto-hub");

app.Run();
