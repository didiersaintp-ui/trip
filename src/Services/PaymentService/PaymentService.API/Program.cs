using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PaymentService.Application.Validators;
using PaymentService.Domain.Repositories;
using PaymentService.Domain.Services;
using PaymentService.Infrastructure.EventHandlers;
using PaymentService.Infrastructure.Persistence;
using PaymentService.Infrastructure.Repositories;
using PaymentService.Infrastructure.Stripe;
using Serilog;
using BuildingBlocks.EventBus.Abstractions;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "PaymentService")
    .WriteTo.Console()
    .WriteTo.File("logs/payment-service-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Payment Service API",
        Version = "v1",
        Description = "Payment processing service with Stripe integration"
    });
});

// Configure Database
builder.Services.AddDbContext<PaymentDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("PaymentDatabase"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        });
});

// Configure Stripe
builder.Services.Configure<StripeConfiguration>(
    builder.Configuration.GetSection(StripeConfiguration.SectionName));

// Validate Stripe configuration on startup
var stripeConfig = builder.Configuration
    .GetSection(StripeConfiguration.SectionName)
    .Get<StripeConfiguration>();

if (stripeConfig != null && stripeConfig.Enabled)
{
    try
    {
        stripeConfig.Validate();
        Log.Information("Stripe configuration validated successfully");
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "Invalid Stripe configuration");
        throw;
    }
}

// Register MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(PaymentService.Application.Commands.CreatePaymentIntentCommand).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(PaymentService.Domain.Events.PaymentCompletedEvent).Assembly);
});

// Register FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CreatePaymentIntentCommandValidator>();

// Register AutoMapper (if needed)
// builder.Services.AddAutoMapper(typeof(Program).Assembly);

// Register repositories
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();

// Register domain services
builder.Services.AddScoped<IPaymentProcessorService, StripePaymentService>();
builder.Services.AddScoped<StripeWebhookHandler>();

// Register domain event handlers
builder.Services.AddScoped<INotificationHandler<PaymentService.Domain.Events.PaymentCompletedEvent>, PaymentCompletedEventHandler>();
builder.Services.AddScoped<INotificationHandler<PaymentService.Domain.Events.PaymentFailedEvent>, PaymentFailedEventHandler>();

// Register Event Bus (RabbitMQ) - assuming it's configured in BuildingBlocks
// Note: You'll need to configure this based on your EventBus implementation
// builder.Services.AddEventBus(builder.Configuration);

// Register integration event handlers
// builder.Services.AddTransient<IIntegrationEventHandler<BookingCreatedIntegrationEvent>, BookingCreatedEventHandler>();

// CORS (if needed for frontend)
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
    .AddDbContextCheck<PaymentDbContext>("database");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Payment Service API v1");
    });
}

// IMPORTANT: HTTPS is required for PCI-DSS compliance
app.UseHttpsRedirection();

// CORS
app.UseCors("AllowAll");

// Authentication & Authorization (add when implemented)
// app.UseAuthentication();
// app.UseAuthorization();

app.MapControllers();

// Health check endpoints
app.MapHealthChecks("/health");

// Database migration on startup (only in development)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    try
    {
        await dbContext.Database.MigrateAsync();
        Log.Information("Database migration completed successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Error during database migration");
    }
}

Log.Information("Payment Service starting...");
Log.Information("Stripe integration enabled: {StripeEnabled}", stripeConfig?.Enabled ?? false);

try
{
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Payment Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
