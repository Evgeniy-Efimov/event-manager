using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using EventManager.Infrastructure.Constants;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EventManager.Infrastructure.BackgroundServices;

public class BookingBackgroundService(
    ILogger<BookingBackgroundService> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    private static readonly TimeSpan PollingDelay = TimeSpan.FromSeconds(
        BookingBackgroundServiceConstants.PollingDelaySeconds);
    private static readonly TimeSpan ProcessingDelay = TimeSpan.FromSeconds(
        BookingBackgroundServiceConstants.ProcessingDelaySeconds);

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("BookingBackgroundService is running");

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using var scope = scopeFactory.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                var batch = await bookingService.GetPendingBookingsAsync(cancellationToken: cancellationToken);

                if (batch.Count > 0)
                    await ProcessBookingBatchAsync(batch, cancellationToken);

                await Task.Delay(PollingDelay, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("BookingBackgroundService stopped gracefully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "BookingBackgroundService stopped due to error");
        }
    }

    private async Task ProcessBookingBatchAsync(IReadOnlyList<Booking> batch, CancellationToken cancellationToken)
    {
        logger.LogInformation("Start processing Bookings batch (size: {BatchSize})", batch.Count);

        await Parallel.ForEachAsync(
            batch,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = BookingBackgroundServiceConstants.MaxParallelTasksCount,
                CancellationToken = cancellationToken
            },
            async (booking, token) =>
            {
                using var scope = scopeFactory.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                await ProcessBookingAsync(booking, bookingService, token);
            });
    }

    private async Task ProcessBookingAsync(Booking booking, IBookingService bookingService, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Start processing Booking '{BookingId}'", booking.Id);

            await Task.Delay(ProcessingDelay, cancellationToken);
            await bookingService.ConfirmAsync(booking.Id, cancellationToken);

            logger.LogInformation("Booking '{BookingId}' confirmed", booking.Id);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception processEx)
        {
            await RejectFailedBookingAsync(booking.Id, processEx, bookingService, cancellationToken);
        }
    }

    private async Task RejectFailedBookingAsync(Guid bookingId, Exception processEx, IBookingService bookingService, CancellationToken cancellationToken)
    {
        try
        {
            await bookingService.RejectAsync(bookingId, cancellationToken);

            logger.LogWarning(processEx, "Booking '{BookingId}' rejected after processing error", bookingId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to reject Booking '{BookingId}' after processing error", bookingId);
        }
    }
}
