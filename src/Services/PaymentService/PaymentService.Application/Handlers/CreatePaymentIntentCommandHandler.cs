using MediatR;
using PaymentService.Application.Commands;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Repositories;
using PaymentService.Domain.Services;
using PaymentService.Domain.ValueObjects;
using BuildingBlocks.Common.Results;
using BuildingBlocks.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace PaymentService.Application.Handlers;

/// <summary>
/// Handler for CreatePaymentIntentCommand
/// </summary>
public class CreatePaymentIntentCommandHandler : IRequestHandler<CreatePaymentIntentCommand, Result<PaymentIntentDto>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentProcessorService _paymentProcessor;
    private readonly ILogger<CreatePaymentIntentCommandHandler> _logger;

    public CreatePaymentIntentCommandHandler(
        IPaymentRepository paymentRepository,
        IPaymentProcessorService paymentProcessor,
        ILogger<CreatePaymentIntentCommandHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _paymentProcessor = paymentProcessor;
        _logger = logger;
    }

    public async Task<Result<PaymentIntentDto>> Handle(
        CreatePaymentIntentCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Check for duplicate using idempotency key
            var existingPayment = await _paymentRepository.GetByIdempotencyKeyAsync(
                request.IdempotencyKey,
                cancellationToken);

            if (existingPayment != null)
            {
                _logger.LogInformation(
                    "Payment intent already exists for idempotency key {IdempotencyKey}",
                    request.IdempotencyKey);

                return Result<PaymentIntentDto>.Success(MapToDto(existingPayment.PaymentIntent));
            }

            // Parse payment method
            if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var paymentMethod))
            {
                return Result<PaymentIntentDto>.Failure("Invalid payment method");
            }

            // Create money value object
            var amount = Money.Create(request.Amount, request.Currency);

            // Create payment intent with Stripe
            var intentResult = await _paymentProcessor.CreatePaymentIntentAsync(
                amount,
                paymentMethod,
                request.BookingId,
                request.UserId,
                request.IdempotencyKey,
                request.Metadata,
                cancellationToken);

            if (intentResult.ErrorMessage != null)
            {
                _logger.LogError(
                    "Failed to create payment intent: {Error}",
                    intentResult.ErrorMessage);
                return Result<PaymentIntentDto>.Failure(intentResult.ErrorMessage);
            }

            // Create payment intent entity
            var paymentIntentEntity = Domain.Entities.PaymentIntent.Create(
                intentResult.PaymentIntentId,
                amount,
                paymentMethod,
                intentResult.ClientSecret,
                request.BookingId,
                request.UserId,
                request.IdempotencyKey,
                request.Metadata);

            // Create payment aggregate
            var payment = Payment.Create(
                paymentIntentEntity,
                request.BookingId,
                request.UserId,
                amount,
                paymentMethod,
                request.IdempotencyKey,
                request.Metadata);

            // Save to database
            await _paymentRepository.AddAsync(payment, cancellationToken);
            await _paymentRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Payment intent created successfully: {PaymentIntentId} for booking {BookingId}",
                intentResult.PaymentIntentId,
                request.BookingId);

            return Result<PaymentIntentDto>.Success(MapToDto(paymentIntentEntity));
        }
        catch (DomainException ex)
        {
            _logger.LogError(ex, "Domain error while creating payment intent");
            return Result<PaymentIntentDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while creating payment intent");
            return Result<PaymentIntentDto>.Failure("An unexpected error occurred");
        }
    }

    private static PaymentIntentDto MapToDto(Domain.Entities.PaymentIntent intent)
    {
        return new PaymentIntentDto
        {
            Id = intent.Id,
            StripePaymentIntentId = intent.StripePaymentIntentId,
            ClientSecret = intent.ClientSecret,
            Amount = intent.Amount.Amount,
            Currency = intent.Amount.Currency,
            PaymentMethod = intent.PaymentMethod.ToString(),
            Status = intent.Status.ToString(),
            BookingId = intent.BookingId,
            UserId = intent.UserId,
            CreatedAt = intent.CreatedAt
        };
    }
}
