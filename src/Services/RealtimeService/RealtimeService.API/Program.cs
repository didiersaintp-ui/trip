using Microsoft.EntityFrameworkCore;
using RealtimeService.API.Hubs;
using RealtimeService.Application.Mappers;
using RealtimeService.Domain.Repositories;
using RealtimeService.Infrastructure.BackgroundServices;
using RealtimeService.Infrastructure.GtfsRealtime;
using RealtimeService.Infrastructure.Parsers;
using RealtimeService.Infrastructure.Persistence;
using RealtimeService.Infrastructure.Redis;
using RealtimeService.Infrastructure.Repositories;
using RealtimeService.Infrastructure.Siri;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "RealtimeService API", Version = "v1" });
});

// CORS configuration for SignalR and API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// SignalR for real-time streaming
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true;
    options.KeepAliveInterval = TimeSpan.FromSeconds(10);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

// MediatR for CQRS
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RealtimeService.Application.Queries.GetTripUpdatesQuery).Assembly);
});

// AutoMapper
builder.Services.AddAutoMapper(typeof(RealtimeProfile));

// Database context (optional, for archiving/analytics)
var connectionString = builder.Configuration.GetConnectionString("RealtimeDb");
if (!string.IsNullOrEmpty(connectionString))
{
    builder.Services.AddDbContext<RealtimeDbContext>(options =>
        options.UseNpgsql(connectionString));
}

// Redis connection
var redisConnectionString = builder.Configuration.GetConnectionString("Redis")
    ?? builder.Configuration["Redis:ConnectionString"]
    ?? "localhost:6379";

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = ConfigurationOptions.Parse(redisConnectionString);
    configuration.AbortOnConnectFail = false;
    configuration.ConnectRetry = 3;
    configuration.ConnectTimeout = 5000;
    return ConnectionMultiplexer.Connect(configuration);
});

// Infrastructure services
builder.Services.AddSingleton<RealtimeRedisService>();
builder.Services.AddScoped<IRealtimeRepository, RealtimeRepository>();

// Parsers
builder.Services.AddSingleton<GtfsRtParser>();
builder.Services.AddSingleton<SiriParser>();

// HTTP clients for feed consumers
builder.Services.AddHttpClient<GtfsRtConsumerService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "RealtimeService/1.0");
});

builder.Services.AddHttpClient<SiriConsumerService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "RealtimeService/1.0");
});

// Consumer services
builder.Services.AddSingleton<GtfsRtConsumerService>();
builder.Services.AddSingleton<SiriConsumerService>();

// Background services for polling
var enableGtfsRtPolling = builder.Configuration.GetValue<bool>("GtfsRealtime:EnablePolling", true);
if (enableGtfsRtPolling)
{
    builder.Services.AddHostedService<GtfsRtPollingService>();
}

var enableSiriPolling = builder.Configuration.GetValue<bool>("Siri:EnablePolling", true);
if (enableSiriPolling)
{
    builder.Services.AddHostedService<SiriPollingService>();
}

// Health checks
builder.Services.AddHealthChecks()
    .AddCheck<RedisHealthCheck>("redis");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.UseAuthorization();

app.MapControllers();

// Map SignalR hub
app.MapHub<RealtimeHub>("/hubs/realtime");

// Health check endpoint
app.MapHealthChecks("/health");

app.Logger.LogInformation("RealtimeService API started");
app.Logger.LogInformation("SignalR Hub available at: /hubs/realtime");
app.Logger.LogInformation("GTFS-RT Polling: {Enabled}", enableGtfsRtPolling);
app.Logger.LogInformation("SIRI Polling: {Enabled}", enableSiriPolling);

app.Run();
