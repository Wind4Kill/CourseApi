using System.ComponentModel.DataAnnotations;
using CourseApi.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CourseApi.Api.HelpClasses
{
    public class CustomExceptionHandler : IExceptionHandler
    {
        readonly ILogger _logger;
        public CustomExceptionHandler(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger("Exception handler");
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var (statusCode, message, scopeValues) = exception switch
            {
                EntityNotFoundException ex => (StatusCodes.Status404NotFound, "Entity Not Found", ex.Scope),
                EntityAlreadyExistsExceptions ex => (StatusCodes.Status400BadRequest, "Entity Already Exists", ex.Scope),
                UserNotFoundException ex => (StatusCodes.Status404NotFound, "Entity Not Found", ex.Scope),
                CredentialsException ex => (StatusCodes.Status400BadRequest, "Invalid User Input", ex.Scope),
                _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", null)
            };

            ProblemDetails details = new ProblemDetails()
            {
                Status = statusCode,
                Title = message,
                Detail = exception.Message
            };

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);
            using (_logger.BeginScope(scopeValues!))
            {
                _logger.LogError(exception, message: "{ErrorMessage}", message);
            }

            return true;
        }
    }
}