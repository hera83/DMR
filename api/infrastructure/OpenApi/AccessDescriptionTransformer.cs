using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace api.Infrastructure.OpenApi;

/// <summary>Skriver linjen "Adgang: …" sidst i beskrivelsen af hvert endpoint, så Swagger UI viser, hvem der kan bruge det.</summary>
public class AccessDescriptionTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        // Attributterne fra både controlleren og actionen.
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var policies = metadata.OfType<IAuthorizeData>().Select(x => x.Policy).OfType<string>().Distinct().ToList();
        var text = metadata.OfType<IAllowAnonymous>().Any()
            ? AccessDescriptions.Anonymous
            : AccessDescriptions.For(policies) ?? $"Policies: {string.Join(", ", policies)}.";

        var line = $"Adgang: {text}";
        operation.Description = string.IsNullOrWhiteSpace(operation.Description) ? line : $"{operation.Description}\n\n{line}";
        return Task.CompletedTask;
    }
}
