using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Modules.Errors;

public class ValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, 
        Exception exception, 
        CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validationException) return false;

        context.Response.StatusCode = StatusCodes.Status400BadRequest;

        await context.Response.WriteAsJsonAsync(new
        {
            errors = validationException.Errors.Select(error => new
            {
                property = error.PropertyName,
                message = error.ErrorMessage
            })
        }, cancellationToken);

        return true;
    }
}