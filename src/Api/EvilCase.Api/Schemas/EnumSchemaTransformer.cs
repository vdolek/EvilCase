using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EvilBrains.EvilCase.Api.Schemas;

internal sealed class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        // A nullable property says null beside its reference, so the shared component never lists it.
        if (EnumSchema.NamesOrDefault(context.JsonTypeInfo.Type) is { } names)
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum = names;
        }

        return Task.CompletedTask;
    }
}
