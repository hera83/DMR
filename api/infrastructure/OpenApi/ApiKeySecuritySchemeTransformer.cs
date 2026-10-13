using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace api.Infrastructure.OpenApi;

/// <summary>
/// Adds the <c>x-api-key</c> security scheme and a global requirement, so Swagger UI shows an Authorize
/// button and sends the key on every "Try it out" call.
/// </summary>
public class ApiKeySecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[ApiKeyAuthenticationOptions.SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = ApiKeyAuthenticationOptions.HeaderName,
            Description = "API key (master or standard)."
        };

        // The reference must be bound to the document, or it serializes as an empty requirement and
        // Swagger UI never sends the header.
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(ApiKeyAuthenticationOptions.SchemeName, document)] = []
        });

        return Task.CompletedTask;
    }
}
