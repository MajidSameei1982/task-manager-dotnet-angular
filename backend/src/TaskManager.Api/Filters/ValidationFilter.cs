using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;
using FluentValidation.Results;
using TaskManager.Application.Common;

namespace TaskManager.Api.Filters;

public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var argumentType = argument.GetType();
            if (argumentType.IsValueType || argumentType == typeof(string))
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argumentType);
            var validator = context.HttpContext.RequestServices.GetService(validatorType);
            if (validator is null)
            {
                continue;
            }

            var method = validatorType.GetMethod("ValidateAsync", [argumentType, typeof(CancellationToken)]);
            if (method is null)
            {
                continue;
            }

            var task = (Task<ValidationResult>)method.Invoke(validator, [argument, context.HttpContext.RequestAborted])!;
            var result = await task;
            if (result.IsValid)
            {
                continue;
            }

            var errors = result.Errors
                .GroupBy(error => Camel(error.PropertyName))
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).Distinct().ToArray());

            throw new AppValidationException(errors);
        }

        await next();
    }

    private static string Camel(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return "request";
        }

        return char.ToLowerInvariant(name[0]) + name[1..];
    }
}
