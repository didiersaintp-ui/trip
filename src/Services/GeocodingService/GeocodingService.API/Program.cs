using FluentValidation;
using GeocodingService.Application.Handlers;
using GeocodingService.Application.Profiles;
using GeocodingService.Application.Validators;
using GeocodingService.Domain.Services;
using GeocodingService.Infrastructure.Caching;
using GeocodingService.Infrastructure.Clients;
using GeocodingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Refit;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configuration de Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/geocoding-service-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Geocoding Service API", Version = "v1" });
});

// Configuration de la base de données PostgreSQL avec PostGIS
var connectionString = builder.Configuration.GetConnectionString("GeocodingDb");
builder.Services.AddDbContext<GeocodingDbContext>(options =>
{
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.UseNetTopologySuite();
        npgsqlOptions.MigrationsAssembly("GeocodingService.Infrastructure");
    });
});

// Configuration Redis pour le cache
var redisConnection = builder.Configuration.GetConnectionString("Redis");
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
    options.InstanceName = "GeocodingService:";
});

// Enregistrement des services
builder.Services.AddScoped<GeocodingCacheService>();
builder.Services.AddScoped<IGeocodingService, GeocodingService.Infrastructure.Services.GeocodingService>();
builder.Services.AddScoped<GeocodingService.Infrastructure.Services.OsmImportService>();

// Configuration des clients HTTP avec Refit et Polly

// Client BAN (Base Adresse Nationale)
var banRetryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

builder.Services.AddRefitClient<IBanApiClient>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri("https://api-adresse.data.gouv.fr");
        c.Timeout = TimeSpan.FromSeconds(30);
    })
    .AddPolicyHandler(banRetryPolicy);

// Client Nominatim (fallback)
var nominatimRetryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

var nominatimBaseUrl = builder.Configuration["Nominatim:BaseUrl"] ?? "https://nominatim.openstreetmap.org";

builder.Services.AddRefitClient<INominatimClient>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(nominatimBaseUrl);
        c.Timeout = TimeSpan.FromSeconds(30);
        // Nominatim requires a User-Agent
        c.DefaultRequestHeaders.Add("User-Agent", "TripPlanner/1.0 (geocoding-service)");
    })
    .AddPolicyHandler(nominatimRetryPolicy);

// MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(SearchAddressQueryHandler).Assembly);
});

// AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<SearchAddressQueryValidator>();

// CORS (si nécessaire)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString!)
    .AddRedis(redisConnection!);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

// Appliquer les migrations au démarrage (en développement uniquement)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<GeocodingDbContext>();
    try
    {
        await dbContext.Database.MigrateAsync();
        Log.Information("Database migrations applied successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Error applying database migrations");
    }
}

Log.Information("Starting Geocoding Service...");

app.Run();
