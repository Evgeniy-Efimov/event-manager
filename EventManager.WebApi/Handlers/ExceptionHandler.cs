using EventManager.Domain.Models.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.WebApi.Handlers;

public class ExceptionHandler(ILogger<ExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = exception switch
        {
            NotFoundException notFoundException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource not found",
                Detail = notFoundException.Message,
                Instance = httpContext.Request.Path
            },
            ValidationException validationException => new ValidationProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = validationException.Message,
                Instance = httpContext.Request.Path
            },
            StartedEventBookingException startedEventBookingException => new ValidationProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = startedEventBookingException.Message,
                Instance = httpContext.Request.Path
            },
            InvalidCredentialsException invalidCredentialsException => new ValidationProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = invalidCredentialsException.Message,
                Instance = httpContext.Request.Path
            },
            NoAvailableSeatsException noAvailableSeatsException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = noAvailableSeatsException.Message,
                Instance = httpContext.Request.Path
            },
            BookingLimitExceededException bookingLimitExceededException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = bookingLimitExceededException.Message,
                Instance = httpContext.Request.Path
            },
            UserAlreadyExistsException userAlreadyExistsException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = userAlreadyExistsException.Message,
                Instance = httpContext.Request.Path
            },
            AuthenticationFailedException authenticationFailedException => new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Detail = authenticationFailedException.Message,
                Instance = httpContext.Request.Path
            },
            InsufficientPermissionsException insufficientPermissionsException => new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Detail = insufficientPermissionsException.Message,
                Instance = httpContext.Request.Path
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal server error",
                Detail = "An unexpected error occurred",
                Instance = httpContext.Request.Path
            }
        };

        if (problemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Request processing error");
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;
        httpContext.Response.ContentType = "application/json";

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}