using BookingService.Application.MappingProfiles;
using BookingService.Application.Sagas;
using BookingService.Application.Validators;
using BookingService.Domain.Repositories;
using BookingService.Domain.Services;
using BookingService.Infrastructure.EventHandlers;
using BookingService.Infrastructure.Persistence;
using BookingService.Infrastructure.Repositories;
using BookingService.Infrastructure.Services;
using BookingService.Infrastructure.Services.TransportApiClients;
using BookingService.Infrastructure.WalletIntegration;
using BuildingBlocks.Common.Behaviors;
using BuildingBlocks.Common.Middleware;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Booking Service API",
        Version = "v1",
        Description = "API for managing travel bookings in the Trip multimodal transport platform"
    });
});

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Database=bookingdb;Username=postgres;Password=postgres";

builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseNpgsql(connectionString));

// MediatR with Validation Pipeline
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CreateBookingCommandValidator).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// FluentValidation
builder.Services.AddValidatorsFromAssembly(typeof(CreateBookingCommandValidator).Assembly);

// AutoMapper
builder.Services.AddAutoMapper(typeof(BookingMappingProfile).Assembly);

// Repositories
builder.Services.AddScoped<IBookingRepository, BookingRepository>();

// Domain Services
builder.Services.AddScoped<ITicketGeneratorService, TicketGeneratorService>();

// Infrastructure Services
builder.Services.AddScoped<AppleWalletService>();
builder.Services.AddScoped<GoogleWalletService>();
builder.Services.AddHttpClient<ISncfConnectClient, SncfConnectClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["SncfConnect:BaseUrl"] ?? "https://api.sncf.com");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Saga
builder.Services.AddScoped<BookingPaymentSaga>();

// Event Handlers
builder.Services.AddScoped<BookingCreatedEventHandler>();
builder.Services.AddScoped<BookingConfirmedEventHandler>();
builder.Services.AddScoped<BookingCancelledEventHandler>();
builder.Services.AddScoped<PaymentCompletedEventHandler>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Global Exception Handler
builder.Services.AddGlobalExceptionHandler();

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configure the HTTP request pipeline
// Global Exception Handler (must be early in pipeline)
app.UseGlobalExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Booking Service API v1");
        options.RoutePrefix = string.Empty; // Swagger at root
    });
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Database migration on startup (development only)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    try
    {
        await dbContext.Database.MigrateAsync();
        app.Logger.LogInformation("Database migration completed successfully");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred while migrating the database");
    }
}

app.Logger.LogInformation("Booking Service started successfully");

app.Run();
