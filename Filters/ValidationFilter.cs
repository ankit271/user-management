using FluentValidation;

namespace UserManagementApi.Filters;

/// <summary>
/// Minimal API endpoint filter that validates request models of type <typeparamref name="TRequest"/> using FluentValidation.
/// </summary>
public sealed class ValidationFilter<TRequest> : IEndpointFilter where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var validator = context.HttpContext.RequestServices.GetService<IValidator<TRequest>>();
        if (validator is null)
        {
            return await next(context);
        }

        var model = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (model is null)
        {
            return TypedResults.Problem(
                title: "Invalid request payload",
                detail: $"Expected a valid {typeof(TRequest).Name} JSON body.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var validationResult = await validator.ValidateAsync(model, context.HttpContext.RequestAborted);
        if (!validationResult.IsValid)
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<ValidationFilter<TRequest>>>();

            logger.LogWarning(
                "Validation failed for {RequestType} on {Method} {Path}: {Errors}",
                typeof(TRequest).Name,
                context.HttpContext.Request.Method,
                context.HttpContext.Request.Path,
                validationResult.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

            return TypedResults.ValidationProblem(validationResult.ToDictionary());
        }

        return await next(context);
    }
}
