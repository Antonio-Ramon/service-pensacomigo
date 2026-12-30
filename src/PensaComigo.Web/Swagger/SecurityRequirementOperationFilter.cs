using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PensaComigo.Web.Swagger;

public class SecurityRequirementOperationFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        foreach (var api in context.ApiDescriptions)
        {
            var metadata = api.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAllowAnonymous>().Any()) continue;
            if (!metadata.OfType<IAuthorizeData>().Any()) continue;

            if (!document.Paths.TryGetValue("/" + api.RelativePath, out var path)) continue;
            if (api.HttpMethod is null) continue;
            if (!path.Operations!.TryGetValue(HttpMethod.Parse(api.HttpMethod), out var operation)) continue;

            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
                },
            ];
        }
    }
}
