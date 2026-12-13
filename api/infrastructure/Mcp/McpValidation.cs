using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace api.Infrastructure.Mcp;

/// <summary>Validerer data-annotations på en RequestDto inkl. under-objekter og lister, som [ApiController] gør i API'et.</summary>
public static class McpValidation
{
    public static void Validate(object request)
    {
        List<string> errors = [];
        Collect(request, string.Empty, errors);
        if (errors.Count > 0)
        {
            throw McpErrors.BadRequest("Ugyldigt input. " + string.Join(" ", errors));
        }
    }

    private static void Collect(object instance, string path, List<string> errors)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        errors.AddRange(results.Select(result =>
            $"{path}{string.Join(", ", result.MemberNames.Select(JsonNamingPolicy.CamelCase.ConvertName))}: {result.ErrorMessage}"));

        foreach (var property in instance.GetType().GetProperties().Where(x => x.CanRead && x.GetIndexParameters().Length == 0))
        {
            var value = property.GetValue(instance);
            var name = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
            if (value is IEnumerable items and not string)
            {
                var index = 0;
                foreach (var item in items)
                {
                    if (IsComplex(item))
                    {
                        Collect(item!, $"{path}{name}[{index}].", errors);
                    }
                    index++;
                }
            }
            else if (IsComplex(value))
            {
                Collect(value!, $"{path}{name}.", errors);
            }
        }
    }

    private static bool IsComplex(object? value) => value is not null and not string && !value.GetType().IsValueType;
}
