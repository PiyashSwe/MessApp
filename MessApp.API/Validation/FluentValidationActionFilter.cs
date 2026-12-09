using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MessApp.API.Validation;

public sealed class FluentValidationActionFilter : IAsyncActionFilter
{
    private static readonly MethodInfo ValidateMethod = typeof(FluentValidationActionFilter)
        .GetMethod(nameof(ValidateTypedAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var failures = new List<ValidationFailure>();
        foreach (var argument in context.ActionArguments.Values.Where(x => x is not null))
        {
            var validatorType = typeof(IValidator<>).MakeGenericType(argument!.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not { } validator) continue;

            var method = ValidateMethod.MakeGenericMethod(argument.GetType());
            var task = (Task<ValidationResult>)method.Invoke(null,
                new[] { validator, argument, context.HttpContext.RequestAborted })!;
            var result = await task;
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            await next();
            return;
        }

        var errors = failures.GroupBy(x => x.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).Distinct().ToArray());
        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
        };
        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        context.Result = new BadRequestObjectResult(problem);
    }

    private static Task<ValidationResult> ValidateTypedAsync<T>(object validator, object instance, CancellationToken token)
        where T : notnull => ((IValidator<T>)validator).ValidateAsync((T)instance, token);
}
